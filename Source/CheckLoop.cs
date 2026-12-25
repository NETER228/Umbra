#if DIAGNOSTICS
using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Timer=System.Windows.Forms.Timer;
namespace Umbra
{
    internal static partial class Program
    {
        static int CheckProfile(){
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset))
            using(var studio=new Studio(new Options(),signal))
            using(var timer=new Timer{Interval=800}) {
                int phase=0;
                var process=Process.GetCurrentProcess();
                var watch=Stopwatch.StartNew();
                double stamp=0,cpu=0;
                long prev=0;
                timer.Tick+=(s,e)=>{
                    process.Refresh();
                    if(phase++==0){
                        stamp=watch.Elapsed.TotalSeconds;
                        cpu=process.TotalProcessorTime.TotalSeconds;
                        prev=studio.Engine.PreviewCount;timer.Interval=3400;
                    }else{
                        double dt=watch.Elapsed.TotalSeconds-stamp;
                        var window=studio.Gallery;
                        Console.WriteLine("full repaints "+window.FullPaintCount+", preview "+window.PartPaintCount);
                        Console.WriteLine("fps "+((studio.Engine.PreviewCount-prev)/dt).ToString("F1")+
                            " CPU "+((process.TotalProcessorTime.TotalSeconds-cpu)*100/dt/Environment.ProcessorCount).ToString("F1")+"% Private MB "+(process.PrivateMemorySize64>>20));
                        timer.Stop();studio.Quit();
                    }
                };
                timer.Start();studio.Run(false);
            }
            return 0;
        }
        static int CheckLifecycle(string[] args) {
            var original=Options.Folder;
            Options.Folder=Path.Combine(args[1],"Lifecycle_"+Guid.NewGuid().ToString("N"));
            var old=Backdrop();
            try{
                var test=new Options{Current=0,Active=0,AllMonitors=false,AutoPause=false};
                test.Save();
                Exception fail=null;
                int phase=0;
                long lastFrame=0;
                using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset))
                using(var studio=new Studio(Options.Load(),signal))
                using(var tick=new Timer{Interval=780}) {
                    var q=studio.Engine; var window=studio.Gallery;var cfg=studio.Config;
                    var watch=Stopwatch.StartNew();
                    long start=0;
                    tick.Tick+=(s,e)=>{
                        try{
                            Console.WriteLine("phase="+phase+" t="+watch.ElapsedMilliseconds+" wall="+q.FrameCount+" preview="+q.PreviewCount+" pause="+q.DesktopPaused);
                            switch(phase++) {
                                case 0:
                                    Assert(!window.Visible&&q.Walls.Count==1&&q.Walls[0].Attached,"Silent startup");
                                    start=watch.ElapsedMilliseconds;lastFrame=q.FrameCount;break;
                                case 1:
                                    double fps=(q.FrameCount-lastFrame)*1000.0/(watch.ElapsedMilliseconds-start);
                                    Assert(fps>10&&fps<=28,"Clock rate");
                                    Console.WriteLine("Main loop "+fps.ToString("F1")+" fps");
                                    studio.Pause();break;
                                case 2:lastFrame=q.FrameCount;break;
                                case 3:
                                    Assert(q.FrameCount==lastFrame&&cfg.Pause,"Paused timer still renders");
                                    studio.Pause();signal.Set();break;
                                case 4:
                                    Assert(window.CanPaint&&q.PreviewCount>1,"Tray activation");
                                    Assert(!DesktopLayer.Covered(window.PreviewScreenRect,window.Handle),"Preview unexpectedly obscured");
                                    window.TestClick("nextSheet",true);window.TestClick("wall9",true);window.TestClick("apply",true);
                                    break;
                                case 5:
                                    Assert(cfg.Active==9&&Options.Load().Active==9,"Saved new wallpaper");
                                    window.TestClick("page1",true);window.TestClick("cover",true);break;
                                case 6:
                                    Assert(cfg.AutoPause,"Coverage setting");
                                    Console.WriteLine("Coverage auto pause="+q.AllCovered);
                                    lastFrame=q.FrameCount;break;
                                case 7:
                                    if(q.AllCovered)Assert(q.FrameCount==lastFrame,"Covered desktop still animating");
                                    studio.Remove();Assert(!q.DesktopPaused,"Reset");break;
                                case 8:
                                    Assert(q.Walls.Count==0&&Options.Load().Active<0,"Layer removal");
                                    tick.Stop();studio.Quit();break;
                            }
                        }catch(Exception err){fail=err;tick.Stop();studio.Quit();}
                    };
                    tick.Start();studio.Run(true);
                }
                if(fail!=null)throw fail;
                Assert(phase==9,"Loop interrupted");
                Assert(Equals(old,Backdrop()),"Changed system background");
            }finally{
                if(File.Exists(Options.FileName))File.Delete(Options.FileName);
                if(Directory.Exists(Options.Folder))Directory.Delete(Options.Folder);
                Options.Folder=original;
            }
            Console.WriteLine("LIFECYCLE PASS");return 0;
        }
    }
}
#endif
