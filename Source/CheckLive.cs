#if DIAGNOSTICS
using System;
using System.IO;
using System.Threading;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace Umbra
{
    internal static partial class Program
    {
        [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
        [DllImport("user32.dll")]static extern uint GetGuiResources(IntPtr hProcess,uint flag);
        [DllImport("dwmapi.dll")]static extern int DwmFlush();
        static Bitmap PrintLayer(IntPtr h,int w,int ht) {
            var image=new Bitmap(w,ht,PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(image)) {
                IntPtr dc=g.GetHdc();try{PrintWindow(h,dc,2);}finally{g.ReleaseHdc(dc);}
            }
            return image;
        }
        // Verify a rendered surface against the pixels Windows has composed in
        // its wallpaper host. No desktop capture is stored.
        static void CheckPixels(Studio app) {
            var engine=app.Engine;
            var w=engine.Walls[0];
            var layer=w.Layer;
            var size=SystemInformation.VirtualScreen.Size;
            DwmFlush();
            using(var fromShell=PrintLayer(layer.ParentHandle,size.Width,size.Height))
            using(var refTarget=engine.Painter.Gpu.Target(w.Output.W,w.Output.H,IntPtr.Zero)){
                engine.Painter.Draw(refTarget,Scene.Library[app.Config.Active].Id,w.State.Values,w.Field);
                using(var expected=engine.Painter.Gpu.Snapshot(refTarget)){
                    int samples=0;double err=0,energy=0,lum=0;
                    for(int i=1;i<47;i++)for(int j=1;j<25;j++) {
                        int x=i*w.Display.Bounds.Width/48,y=j*w.Display.Bounds.Height/26;
                        var p=new Point(w.Display.Bounds.X+x,w.Display.Bounds.Y+y);
                        Win.ScreenToClient(layer.ParentHandle,ref p);
                        var a=fromShell.GetPixel(p.X,p.Y);
                        var b=expected.GetPixel(x*expected.Width/w.Display.Bounds.Width,y*expected.Height/w.Display.Bounds.Height);
                        samples++;
                        err+=Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);
                        energy+=b.R+b.G+b.B;
                        lum+=a.R+a.G+a.B;
                    }
                    Console.WriteLine("Wallpaper pixels: samples="+samples+" expected="+(energy/(samples*3)).ToString("F2")+
                        " observed="+(lum/(samples*3)).ToString("F2")+" mean error="+(err/(samples*3)).ToString("F2"));
                }
            }
        }
        static int CheckLive(string[] args) {
            string dir=args[1];
            var before=Backdrop();
            var pts=ShellIcons.Read(out _,out var size);
            var opts=new Options{AutoPause=false,AllMonitors=false};
            var process=Process.GetCurrentProcess();
            var log=Stopwatch.StartNew();
            using(var studio=new Studio(opts,null,true)){
                var engine=studio.Engine;
                var ui=studio.Gallery;
                studio.EnsureImages();
                var screen=Screen.PrimaryScreen;
                Action tick=()=>{
                    Application.DoEvents();
                    var preview=ui.ShowPreview?ui.PreviewScreenRect:Rectangle.Empty;
                    if(engine.Tick(preview,ui.PreviewPaused&&!studio.Full,screen))ui.RenderChanged();
                };
                void Pump(int ms) {
                    var deadline=log.ElapsedMilliseconds+ms;
                    do{tick();Thread.Sleep(10);}while(log.ElapsedMilliseconds<deadline);
                }
                studio.ShowWindow();
                Pump(460);
                Console.WriteLine("Window: "+ui.Bounds+" preview "+ui.PreviewRect+" zoom "+ui.Zoom);
                Assert(engine.Small?.Image!=null,"Missing preview");
                engine.Icons.Request(); Thread.Sleep(350);Assert(engine.Icons.Latest.Points.Length==pts.Length,"Icon reader worker");
                ui.Snapshot(Path.Combine(dir,"Window.png"));
                ui.TestClick("filter5",true);ui.TestClick("wall10",true);Pump(160);
                ui.TestClick("apply",true);Pump(200);
                Assert(opts.Active==10&&engine.Walls.Count==1,"Bloom on desktop");
                CheckPixels(studio);
                ui.TestClick("effects",true);ui.TestClick("fx2",true);ui.TestClick("fx4",true);ui.TestClick("closeFx",true);
                Pump(205);CheckPixels(studio);
                ui.TestClick("page2",true);Pump(130);
                ui.TestEntry("76561197960435530","","Андрей");ui.TestClick("saveFriend",true);
                var contact=studio.Friends.People[0];
                contact.Observe(new Observation(Presence.Offline),0);
                if(contact.Observe(new Observation(Presence.Here),44))studio.OnArrival(contact);
                Pump(370);
                Assert(engine.Live.Shown!=null&&engine.Live.Shown.Name=="Андрей","Arrival reached desktop");
                ui.TestClick("privacy",true);Pump(132);
                Assert(engine.Live.Shown==null,"Clear public name");
                ui.TestClick("stay",true);Pump(430);
                Assert(engine.Live.Shown!=null&&engine.Live.Shown.Name=="Друг","Private continuous signal");
                ui.TestClick("watch",true);ui.TestClick("page0",true);
                ui.TestClick("filter2",true);ui.TestClick("wall3",true);Pump(180);
                ui.TestClick("filter1",true);ui.TestClick("wall0",true);
                ui.TestClick("apply",true);
                Pump(350);
                Console.WriteLine("Active "+opts.Active+" wall attached="+engine.Walls[0].Attached);
                Assert(opts.Active==0&&engine.Walls.Count==1,"Apply");
                ui.Snapshot(Path.Combine(dir,"Active.png"));
                CheckPixels(studio);
                ui.TestClick("status",true);Pump(130);
                int start=(int)engine.FrameCount;
                Pump(197);
                Assert(opts.Pause&&engine.FrameCount==start,"Pause");
                ui.TestClick("status",true);Pump(196);
                Assert(!opts.Pause&&engine.FrameCount>start,"Resume");
                ui.TestClick("page1",true);ui.TestClick("scale2",true);Pump(165);
                Assert(engine.Walls[0].Output.W==screen.Bounds.Width,"Scale change");
                ui.TestClick("page0",true);
                ui.TestClick("expand",true);Pump(320);
                Assert(studio.Full&&engine.Large!=null,"Full preview");
                Form.ActiveForm?.Close();
                Pump(180);Assert(!studio.Full,"Full exit");
                ui.TestClick("filter2",true);ui.TestClick("wall5",true);Pump(124);
                ui.TestClick("apply",true);
                Pump(180);CheckPixels(studio);
                Assert(opts.Active==5,"Scene change");
                ui.TestClick("apply",true);Pump(150);
                Assert(engine.Walls.Count==0&&opts.Active<0,"Remove");
                ui.TestClick("filter1",true);ui.TestClick("wall0",true);ui.TestClick("apply",true);Pump(106);
                ui.Close();Pump(86);
                Assert(!ui.Visible&&engine.Walls.Count==1&&engine.Small==null,"Tray mode");
                Console.WriteLine("Window commands, apply, pause, resize, full preview, switch, close to tray OK");
                process.Refresh();
                var mem=process.PrivateMemorySize64;
                long count=engine.FrameCount;long mark=log.ElapsedMilliseconds;var cpu=process.TotalProcessorTime;
                Pump(2260);process.Refresh();
                double elapsed=(log.ElapsedMilliseconds-mark)*.001;
                Console.WriteLine("Desktop fps "+((engine.FrameCount-count)/elapsed).ToString("F1")+" CPU "+((process.TotalProcessorTime-cpu).TotalSeconds*100/(elapsed*Environment.ProcessorCount)).ToString("F1")+"% Private MB "+(process.PrivateMemorySize64>>20)+", change "+((process.PrivateMemorySize64-mem)>>20)+" GDI count "+GetGuiResources(process.Handle,0));
                studio.Remove();
                Assert(!engine.DesktopPaused,"Reset pause");
            }
            Application.DoEvents();
            var pts2=ShellIcons.Read(out _,out var size2);
            Console.WriteLine("Explorer locations unchanged="+new IconSnapshot(pts,size).Same(new IconSnapshot(pts2,size2)));
            Assert(Equals(Backdrop(),before),"Wallpaper setting modified");
            Console.WriteLine("LIVE PASS");return 0;
        }
    }
}
#endif
