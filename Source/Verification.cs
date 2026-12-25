#if DIAGNOSTICS
using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;

namespace Umbra
{
    internal sealed partial class Gallery
    {
        public void TestClick(string key,bool real=false) {
            if(real)Refresh();
            else using(var b=new Bitmap(ClientSize.Width,ClientSize.Height))using(var g=Graphics.FromImage(b))DrawAll(g);
            var hit=hits.FirstOrDefault(b=>b.Key==key);
            if(hit==null)throw new InvalidOperationException("Target missing: "+key);
            var r=hit.Box;
            var pt=Point.Round(new PointF((r.X+r.Width*.5f)*Zoom,(r.Y+r.Height*.5f)*Zoom));
            if(HitAt(pt)!=hit)throw new InvalidOperationException("Conflicting hit: "+key);
            var e=new MouseEventArgs(MouseButtons.Left,1,pt.X,pt.Y,0);
            OnMouseDown(e);OnMouseUp(e);
        }
        public void TestDrag(float x,float y,float endX,float endY){
            MouseEventArgs At(float px,float py)=>new MouseEventArgs(MouseButtons.Left,1,(int)Math.Round(px*Zoom),(int)Math.Round(py*Zoom),0);
            using(var b=new Bitmap(ClientSize.Width,ClientSize.Height))using(var g=Graphics.FromImage(b))DrawAll(g);
            OnMouseDown(At(x,y));OnMouseMove(At(endX,endY));OnMouseUp(At(endX,endY));
        }
        public void TestKey(Keys k){var m=new Message();ProcessCmdKey(ref m,k);}
    }
    internal static partial class Program
    {
        static unsafe byte[] PixelArray(Bitmap b) {
            var bytes=new byte[b.Width*b.Height*4];
            var bits=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            try {Marshal.Copy(bits.Scan0,bytes,0,bytes.Length);}finally{b.UnlockBits(bits);}
            return bytes;
        }
        static double Delta(byte[] a,byte[] b) {
            long sum=0;
            for(int i=0;i<a.Length;i+=4)for(int c=0;c<3;c++)sum+=Math.Abs((int)a[i+c]-b[i+c]);
            return (double)sum*4/(3*a.Length);
        }
        static int CheckMedia(string[] args){
            string folder=args[1];
            Options.Folder=Path.Combine(folder,"MoviePrefs");
            var cfg=new Options();
            Assert(Scene.Gestures.Length==cfg.Looks.Length,"gesture count");
            Assert(cfg.Looks.All(i=>!i.Icons),"icons default");
            cfg.Looks[0].Icons=true;cfg.Save();
            Assert(Options.Load().Looks[0].Icons,"icon opt in saved");
            using(var app=new Studio(cfg,null,true,1)){
                var g=app.Gallery;app.EnsureImages();
                g.SelectScene(Scene.Index("Ronin"));g.TestClick("filter7");g.TestClick("wall"+Scene.Index("Ronin"));
                g.Snapshot(Path.Combine(folder,"New.png"));
                g.TestClick("files");g.Snapshot(Path.Combine(folder,"Drop.png"));
                foreach(string file in args.Skip(2)){
                    g.ChooseFile(file);
                    var eng=app.Engine;
                    eng.Tick(g.PreviewRect,false,Screen.PrimaryScreen);
                    var first=PixelArray(eng.Small.Image);
                    for(int i=0;i<18;i++){
                        Thread.Sleep(45);eng.Tick(g.PreviewRect,false,Screen.PrimaryScreen);
                    }
                    var second=PixelArray(eng.Small.Image);
                    Assert(Delta(first,second)>1,"movie animation "+file);
                    g.TestClick("preview");
                    eng.Tick(g.PreviewRect,true,Screen.PrimaryScreen);
                    Assert(Delta(second,PixelArray(eng.Small.Image))==0,"pause");
                    g.TestClick("preview");
                    g.Snapshot(Path.Combine(folder,"Movie.png"));
                    Console.WriteLine("OK loop and pause "+file);
                }
                string previous=cfg.PreviewFile;
                string broken=Path.Combine(folder,"bad.mp4");
                File.WriteAllText(broken,"empty");
                try{g.ChooseFile(broken);throw new Exception("Invalid video accepted");}
                catch(MovieError){Assert(cfg.PreviewFile==previous,"Invalid file replaced preview");}
                g.TestClick("local0");
                if(Environment.GetEnvironmentVariable("UMBRA_TEST_DESKTOP")=="1"){
                    cfg.AutoPause=false;
                    g.TestClick("apply");
                    Assert(cfg.WallpaperFile==cfg.PreviewFile&&app.Engine.Walls.Count==Screen.AllScreens.Length,"movie desktop");
                    foreach(var w in app.Engine.Walls)Assert(w.Attached,"attached");
                    var start=app.Engine.FrameCount;
                    for(int i=0;i<24;i++){
                        Thread.Sleep(45);app.Engine.Tick(Rectangle.Empty,false,Screen.PrimaryScreen);
                    }
                    Assert(app.Engine.FrameCount>start+10,"movie present");
                    Console.WriteLine("Desktop movie on "+app.Engine.Walls.Count+" screens");
                    g.TestClick("apply");
                    Assert(cfg.Active<0&&app.Engine.Walls.Count==0,"movie unmount");
                }
                g.TestClick("page0");
                Assert(cfg.PreviewFile==""&&app.Engine.Small==null,"close media");
                cfg.Active=0;cfg.WallpaperFile=args[2];cfg.Save();
                Assert(Options.Load().WallpaperFile==args[2]&&Options.Load().Recent.Count==args.Length-2,"reopen files");
            }
            return 0;
        }
        static void SettingsCheck(string folder) {
            var original=Options.Folder;
            Options.Folder=Path.Combine(folder,"Prefs_"+Guid.NewGuid().ToString("N"));
            try {
                var a=new Options{Current=3,Active=7,AutoPause=false,OnBattery=true,Quality=2,Rate=3,AllMonitors=false,Brightness=2,Pause=true,Period=3};
                a.Roll=-18;a.Diameter=77;a.Opening=14;a.OffsetX=-156;a.OffsetY=120;
                a.Looks[5].Toggle(2);a.Looks[5].Toggle(4);a.Looks[5].Strength=1;
                a.Looks[3].Palette=2;a.Looks[7].Icons=false;a.Looks[7].Mouse=false;
                a.Looks[7].Favorite=a.Looks[9].Favorite=true;
                a.Save();a.Save();
                var b=Options.Load();
                Assert(b.Looks[5].Stack==10&&b.Looks[5].Strength==1,"stacked effects");
                Assert(b.Roll==-18&&b.Diameter==77&&b.Opening==14&&b.OffsetX==-156&&b.OffsetY==120,"Horizon settings");
                Assert(b.Current==3&&b.Active==7&&!b.AutoPause&&b.OnBattery&&b.Quality==2&&b.Rate==3&&!b.AllMonitors&&b.Brightness==2&&b.Pause&&b.Period==3,"Settings round trip");
                Assert(b.Looks[3].Palette==2&&!b.Looks[7].Icons&&!b.Looks[7].Mouse&&b.Looks[9].Favorite&&b.Next(1,true)==9,"Scene settings round trip");
                File.WriteAllText(Options.FileName,"Version=1\nCurrent=Horizon\nActive=Horizon\nRate=2\nHorizon.Palette=1\nHorizon.Mouse=0\nHorizon.Icons=0\nHorizon.Favorite=1\nDunes.Icons=0\n");
                var v1=Options.Load();
                Assert(v1.Current==0&&v1.Active==0&&v1.Rate==2&&v1.Looks[0].Palette==1&&!v1.Looks[0].Mouse&&!v1.Looks[0].Icons&&v1.Looks[0].Favorite&&!v1.Looks[8].Icons&&!v1.Looks[10].Icons&&v1.Looks.All(l=>l.Stack==0),"Version 1 migration");
                File.WriteAllText(Options.FileName,"Version=2\nActive=Horizon\nHorizon.Icons=1\nBloom.Icons=1\n");
                Assert(Options.Load().Looks.All(l=>!l.Icons),"v2 icon defaults");
                File.WriteAllText(Options.FileName,"Version=3\nCurrent=Vigil\nActive=Dove\nRelay.Favorite=1\nLattice.Favorite=1\nRonin.Palette=2\n");
                var retired=Options.Load();
                Assert(retired.Active<0&&retired.Current==0&&!retired.Looks.Any(l=>l.Favorite)&&retired.Looks[Scene.Index("Ronin")].Palette==2,"Removed scenes and retained palettes");
                v1.Save();
                Assert(Options.Load().Looks[0].Favorite&&Options.Load().Active==0,"Version 2 write");
                File.WriteAllText(Options.FileName,"Current=X\nActive=Mistake\nRate=hello\nQuality=99\nHorizon.Palette=-1\n");
                b=Options.Load();
                Assert(b.Current==0&&b.Active==-1&&b.Rate==1&&b.Quality==1&&b.Looks[0].Palette==0,"Invalid values");
            }finally {
                if(File.Exists(Options.FileName))File.Delete(Options.FileName);
                if(Directory.Exists(Options.Folder))Directory.Delete(Options.Folder);
                Options.Folder=original;
            }
            Console.WriteLine("Settings: v1 migration, defaults, round trip, replacement, invalid values OK");
        }
        static int SelfTest(string[] args) {
            string folder=args[1];Directory.CreateDirectory(folder);
            SettingsCheck(folder);
            bool warp=args.Contains("warp");
            var wall=new Rectangle(0,0,1920,1080);
            Point[] samples=Enumerable.Range(0,20).Select(j=>new Point((j%5)*302+204,(j/5)*232+201)).ToArray();
            Point[] shifted=samples.Select(p=>new Point(p.X+138,p.Y-83)).ToArray();
            using(var painter=new Painter(warp))
            using(var field=new IconField(painter.Gpu,wall))
            using(var moved=new IconField(painter.Gpu,wall))
            using(var output=painter.Gpu.Target(640,360,IntPtr.Zero)) {
                Console.WriteLine("Rendering on "+painter.Gpu.Adapter);
                Assert(painter.Names.Length==Scene.Library.Length,"Scene count");
                field.Set(samples,60);moved.Set(shifted,60);
                Console.WriteLine("Pixel change (mean absolute channel difference)");
                Console.WriteLine("scene       time    pointer  icons    moved    tone1    tone2");
                foreach(var scene in Scene.Library) {
                    var id=scene.Id;
                    byte[] Frame(float t,PointF? mouse=null,IconField f=null,int color=0) {
                        var state=new Motion(16f/9,t);
                        for(int i=0;i<32;i++)state.Advance(id,1.0/30,t+i/30.0,16f/9,mouse,f);
                        state.Values[8]=color;
                        painter.Draw(output,id,state.Values,f);
                        using(var image=painter.Gpu.Snapshot(output))return PixelArray(image);
                    }
                    var src=Frame(5);
                    double dt=Delta(src,Frame(8.7f)),dm=Delta(src,Frame(5,new PointF(.54f,.25f)));
                    var icons=Frame(5,null,field);
                    double df=Delta(src,icons),df2=Delta(icons,Frame(5,null,moved));
                    double c1=Delta(src,Frame(5,null,null,1)),c2=Delta(src,Frame(5,null,null,2));
                    Console.WriteLine("{0,-11} {1,7:F3} {2,7:F3} {3,7:F3} {4,7:F3} {5,7:F3} {6,7:F3}",id,dt,dm,df,df2,c1,c2);
                    Assert(dt>.02 && dm>.01 && c1>.05 && c2>.05,id+" animation or palette");
                    if(scene.UsesIcons)Assert(df>.005&&df2>.005,id+" missing icon reaction");
                    Assert(src.Max()>100&&src.Average(x=>(int)x)>5,id+" empty frame");
                    using(var image=painter.Image(id,384,600,937,2))Assert(image.Width==384,"Portrait layout");
                    using(var image=painter.Image(id,912,360,100,1))Assert(image.Height==360,"Wide layout");
                }
            }
            var prev=new Motion(16f/9);
            for(int i=0;i<7200;i++){
                prev.Advance("Koi",.05,i*.05,16f/9,new PointF(.2f,.25f),null);
                for(int n=0;n<7;n++) {
                    int off=48+4*n;
                    Assert(Math.Abs(prev.Values[off])<=.89f && Math.Abs(prev.Values[off+1])<=.5f,"Koi outside pond");
                }
            }
            Console.WriteLine("Koi simulation: 7,200 steps with pointer OK");
            using(var app=new Studio(new Options(),null,true,1f)){
                app.EnsureImages();
                var g=app.Gallery;
                g.TestClick("camera");
                Assert(g.CameraVisible,"Camera not opened");
                g.TestDrag(345,225,247,161);
                g.TestDrag(734,226,1068,226);
                g.TestDrag(783,283,678,283);
                g.TestDrag(913,340,1068,340);
                Assert(app.Config.Diameter==125&&app.Config.Opening==14&&app.Config.Roll==-35&&app.Config.OffsetX<0&&app.Config.OffsetY==180,"Camera drag");
                app.Engine.Tick(g.PreviewRect,false,Screen.PrimaryScreen);
                g.Snapshot(Path.Combine(folder,"CameraTest.png"));
                g.TestClick("resetCamera");g.TestClick("doneCamera");
                Assert(!g.CameraVisible&&app.Config.Roll==6&&app.Config.Diameter==100&&app.Config.OffsetX==21,"Camera reset");
                Console.WriteLine("Camera: drag, size, rotation, tilt, reset OK");
                g.TestClick("filter2");g.TestClick("wall3");g.TestClick("color2");g.TestClick("mouse");g.TestClick("tiles");g.TestClick("like");
                Assert(app.Config.Current==3&&app.Config.Looks[3].Palette==2&&!app.Config.Looks[3].Mouse&&app.Config.Looks[3].Icons&&app.Config.Looks[3].Favorite,"Gallery toggles");
                g.TestClick("filter4");g.TestClick("wall3");g.TestClick("like");
                g.TestClick("filter0");g.TestKey(Keys.Right);Assert(app.Config.Current==4,"Arrow key");
                g.TestClick("preview");Assert(g.PreviewPaused,"Preview pause");
                g.TestKey(Keys.Space);Assert(!g.PreviewPaused,"Preview resume");
                g.TestClick("page1");g.TestClick("fps3");g.TestClick("scale0");g.TestClick("bright0");g.TestClick("period1");
                g.TestClick("cover");g.TestClick("battery");g.TestClick("screens");
                Assert(g.Settings&&app.Config.Rate==3&&app.Config.Quality==0&&app.Config.Brightness==0&&app.Config.Period==1&&!app.Config.AutoPause&&app.Config.OnBattery&&!app.Config.AllMonitors,"Settings controls");
                g.TestClick("page0");Assert(!g.Settings,"Back to gallery");
                Console.WriteLine("Gallery: hit targets, filters, favorites, switches, shortcuts OK");
            }
            Console.WriteLine("PASS");
            return 0;
        }
    }
}
#endif
