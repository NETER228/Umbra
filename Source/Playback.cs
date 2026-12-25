using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Texture=Umbra.GraphicsDevice.Texture;

namespace Umbra
{
    internal sealed class Playback : IDisposable
    {
        public readonly Screen Display;
        public readonly DesktopLayer Layer;
        public readonly Texture Output;
        public readonly IconField Field;
        public readonly Motion State;
        public bool Covered;
        public bool First=true;
        public Bitmap Image { get;private set; }
        readonly Painter painter;
        IconSnapshot used;
        int scene;
        public bool IsDesktop=>Layer!=null;
        public bool Attached=>Layer==null||Layer.Attached;
        public Playback(Painter artist,Screen screen,int w,int h,IntPtr parent=default,IntPtr host=default,IntPtr previewWindow=default) {
            painter=artist;Display=screen;
            try {
                if(parent!=IntPtr.Zero)Layer=new DesktopLayer(screen.Bounds,parent,host);
                Output=painter.Gpu.Target(w,h,Layer?.Handle??previewWindow);
                Field=new IconField(painter.Gpu,screen.Bounds);
                State=new Motion((float)w/h);
            }catch{Dispose();throw;}
        }
        public void Draw(Options cfg,int index,double dt,double seconds,IconSnapshot positions,PointF? cursor,Announcer notice=null,Movie movie=null) {
            if(movie!=null){
                var constants=State.Values;
                Array.Clear(constants,0,constants.Length);
                constants[0]=Output.W;constants[1]=Output.H;constants[3]=(float)Output.W/Output.H;
                constants[9]=1;
                constants[210]=(float)movie.Frame.W/movie.Frame.H;
                painter.Gpu.Draw(Output,"Video",constants,null,null,movie.Frame,null);
                Finish();return;
            }
            var look=cfg.Looks[index];
            string id=Scene.Library[index].Id;
            if(look.Icons && used!=positions){
                Field.Set(positions.Points,positions.Size);
                used=positions;
            }
            if(scene!=index){First=true;scene=index;}
            IconField active=look.Icons?Field:null;
            if(!look.Mouse){
                State.Values[4]=State.Values[5]=State.Values[6]=State.Values[7]=0;
                Array.Clear(State.Values,16,32);
            }
            State.Advance(id,dt,seconds,(float)Output.W/Output.H,look.Mouse?cursor:null,active,Options.Speeds[cfg.Tempo]);
            var data=State.Values;
            if(index==0)cfg.ApplyHorizon(data);
            data[8]=look.Palette;data[9]=Options.Levels[cfg.Brightness];
            data[209]=look.Stack;data[197]=look.Strength*.5f;
            painter.Draw(Output,id,data,active,notice?.Shown,notice?.ShownAge??0);
            Finish();
        }
        void Finish(){
            if(Output.Chain==IntPtr.Zero) Image=painter.Gpu.Snapshot(Output,Image);
            else {
                painter.Gpu.Present(Output,First);
                if(First)Layer?.Reveal();
            }
            First=false;
        }
        public static PointF? Pointer(Point screen,Rectangle area) {
            if(!area.Contains(screen))return null;
            return new PointF((screen.X-area.Left-area.Width*.5f)/area.Height,.5f-(screen.Y-area.Top)/(float)area.Height);
        }
        public void Dispose(){
            Image?.Dispose();Image=null;
            Field?.Dispose();Output?.Dispose();Layer?.Dispose();
        }
    }

    internal sealed class Engine : IDisposable
    {
        public readonly Options Config;
        public readonly Announcer Live=new Announcer(),Sample=new Announcer();
        public Painter Painter {get;private set;}
        public readonly IconReader Icons=new IconReader();
        public readonly List<Playback> Walls=new List<Playback>();
        public Playback Small,Large;
        public readonly Stopwatch Clock=Stopwatch.StartNew();
        public bool Locked,PowerPause,AllCovered,Dirty=true;
        public bool DesktopPaused=>Config.Pause||PowerPause||Locked||AllCovered;
        public string Adapter=>Painter.Gpu.Adapter;
        public long FrameCount {get;private set;}
        public long PreviewCount {get;private set;}
        public int Fps=>Painter.Gpu.Software?Math.Min(12,Options.Frames[Config.Rate]):Options.Frames[Config.Rate];
        public double Now=>Clock.Elapsed.TotalSeconds;
        public double SceneTime {get;private set;}=5;
        double lastTick,nextWall,nextSmall,lastSmall,lastWall,nextStatus,nextIcons;
        public Engine(Options cfg){
            Config=cfg;
            Painter=new Painter();
        }
        public void ResetDevice(){
            ClearDisplays();
            Painter?.Dispose();
            Painter=new Painter();
            if(Config.Active>=0)Attach();
        }
        public void ClearDisplays(){
            Unmount();DropPreview();
            Large?.Dispose();Large=null;
        }
        Movie desktopMovie,previewMovie;
        public void OpenPreview(string path,int width,int height){
            var next=new Movie(Painter.Gpu,path,width,height);
            DropPreview();previewMovie=next;
        }
        public void DropPreview(){
            previewMovie?.Dispose();previewMovie=null;
            Small?.Dispose();Small=null;
        }
        public void Unmount(){
            foreach(var w in Walls)w.Dispose();
            desktopMovie?.Dispose();desktopMovie=null;Walls.Clear();AllCovered=false;
        }
        public void Attach(){
            if(Config.Active<0)return;
            var parent=DesktopLayer.FindSurface(out var host);
            var screens=Config.AllMonitors?Screen.AllScreens:new[]{Screen.PrimaryScreen};
            var next=new List<Playback>();
            Movie file=null;
            try {
                foreach(var display in screens) {
                    var r=display.Bounds;
                    double factor=Options.Scales[Config.Quality];
                    if(Painter.Gpu.Software)factor=Math.Min(factor,720.0/r.Width);
                    int w=Math.Max(1,(int)Math.Round(r.Width*factor)),h=Math.Max(1,(int)Math.Round(r.Height*factor));
                    var player=new Playback(Painter,display,w,h,parent,host);
                    next.Add(player);
                    if(file==null&&Config.WallpaperFile!="")file=new Movie(Painter.Gpu,Config.WallpaperFile,w,h);
                    player.Draw(Config,Config.Active,.04,SceneTime,Icons.Latest,null,null,file);
                }
            }catch{
                file?.Dispose();foreach(var w in next)w.Dispose();
                throw;
            }
            Unmount();desktopMovie=file;Walls.AddRange(next);
            Dirty=true;nextStatus=0;
        }
        public void SetBig(IntPtr hwnd,Screen display){
            Large?.Dispose();Large=null;
            if(hwnd==IntPtr.Zero){previewMovie?.Dispose();previewMovie=null;}
            if(hwnd!=IntPtr.Zero){
                double factor=Painter.Gpu.Software?Math.Min(1,768.0/display.Bounds.Width):1;
                Large=new Playback(Painter,display,(int)(display.Bounds.Width*factor),(int)(display.Bounds.Height*factor),previewWindow:hwnd);
                nextSmall=0;
            }
            Dirty=true;
        }
        public void Refresh(){Dirty=true;nextStatus=0;nextSmall=nextWall=0;}
        static bool Due(double t,ref double next,int rate){
            if(t+.0001<next)return false;
            next=(next<t-1.0/rate?t:next)+1.0/rate;
            return true;
        }
        public event Action<Exception> PreviewError;
        public bool Tick(Rectangle preview,bool previewPaused,Screen previewScreen) {
            double now=Now;
            bool small=preview.Width>0&&preview.Height>0&&Large==null;
            bool wantsPreview=small||Large!=null;
            double secs=Math.Max(0,Math.Min(.098,now-lastTick));
            lastTick=now;
            if(now>=nextStatus){
                nextStatus=now+.78;
                PowerPause=Config.OnBattery&&SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Offline;
                AllCovered=Walls.Count>0;
                foreach(var w in Walls){
                    if(!w.Attached)throw new InvalidOperationException("Слой рабочего стола перезапущен.");
                    w.Covered=Config.AutoPause&&DesktopLayer.Covered(w.Display);
                    if(!w.Covered)AllCovered=false;
                }
            }
            bool custom=Config.WallpaperFile!="",local=Config.PreviewFile!="";
            bool play=Config.Active>=0&&Walls.Count>0&&!DesktopPaused;
            bool showing=wantsPreview&&!previewPaused&&!Locked;
            Live.Tick(now,secs,play);Sample.Tick(now,secs,showing);
            if(play||showing)SceneTime+=secs*Options.Speeds[Config.Tempo];
            if(now>=nextIcons && !Locked &&
                ((play&&!custom&&Config.Looks[Config.Active].Icons) || (showing&&!local&&Config.Looks[Config.Current].Icons) || Dirty&&
                ((Config.Active>=0&&!custom&&Config.Looks[Config.Active].Icons)||(wantsPreview&&!local&&Config.Looks[Config.Current].Icons)))){
                Icons.Request();nextIcons=now+1.23;
            }
            Point mouse=default;
            if(((play||Dirty)&&Config.Active>=0&&!custom&&Config.Looks[Config.Active].Mouse)||((showing||Dirty&&wantsPreview)&&!local&&Config.Looks[Config.Current].Mouse))
                Win.GetCursorPos(out mouse);
            if(play&&custom)desktopMovie.Advance(Painter.Gpu,secs);
            if(showing&&local&&previewMovie!=null){
                try{previewMovie.Advance(Painter.Gpu,secs);}
                catch(MovieError e){
                    Config.PreviewFile="";DropPreview();PreviewError?.Invoke(e);return false;
                }
            }
            if(Config.Active>=0 && Walls.Count>0 && !Locked && (Dirty || play&&Due(now,ref nextWall,custom?Math.Min(Fps,Movie.Rate):Fps))) {
                foreach(var w in Walls){
                    if(w.Covered&&!Dirty)continue;
                    var pt=Playback.Pointer(mouse,w.Display.Bounds);
                    w.Draw(Config,Config.Active,Math.Min(.12,now-lastWall),SceneTime,Icons.Latest,pt,Live,desktopMovie);
                    FrameCount++;
                }
                lastWall=now;
            }
            bool changed=false;
            if(wantsPreview && !Locked && (Dirty || showing && Due(now,ref nextSmall,Large!=null?Fps:Math.Min(24,Fps)))){
                if(small&&(Small==null||Small.Output.W!=preview.Width||Small.Output.H!=preview.Height||Small.Display.DeviceName!=previewScreen.DeviceName)){
                    Small?.Dispose(); Small=new Playback(Painter,previewScreen,preview.Width,preview.Height);
                }
                var surface=Large??Small;
                var rc=Large==null?preview:surface.Display.Bounds;
                if(local){
                    try{
                        if(previewMovie==null)previewMovie=new Movie(Painter.Gpu,Config.PreviewFile,surface.Output.W,surface.Output.H);

                    }catch(MovieError e){
                        Config.PreviewFile="";DropPreview();PreviewError?.Invoke(e);return false;
                    }
                }
                surface.Draw(Config,Config.Current,Math.Min(.12,now-lastSmall),SceneTime,Icons.Latest,Playback.Pointer(mouse,rc),Sample,local?previewMovie:null);
                lastSmall=now;PreviewCount++;
                changed=true;
            }
            Dirty=false;
            return changed;
        }
        public void Dispose(){ClearDisplays();Icons.Dispose();Painter?.Dispose();}
    }
}
