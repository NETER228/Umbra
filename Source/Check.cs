#if DIAGNOSTICS
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using Microsoft.Win32;

namespace Umbra
{
    internal static partial class Program
    {
        static object Backdrop()=>Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop","Wallpaper",null);
        static void Assert(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
        static int CheckGallery(string[] args){
            string folder=args[1];
            float zoom=args.Length>2?float.Parse(args[2],System.Globalization.CultureInfo.InvariantCulture):1f;
            var watch=Stopwatch.StartNew();
            var opts=new Options();
            if(Array.IndexOf(args,"blue")>=0){
                opts.Looks[0].Palette=1;opts.Looks[0].Mouse=opts.Looks[0].Icons=false;
                opts.Looks[0].Favorite=true;opts.Rate=2;opts.Active=0;
            }
            using(var app=new Studio(opts,null,true,zoom)){
                app.EnsureImages();
                var view=app.Gallery;
                Console.WriteLine("Gallery built in "+watch.ElapsedMilliseconds+"ms at "+view.Zoom);
                app.Engine.Tick(view.PreviewRect,false,Screen.PrimaryScreen);
                view.Snapshot(System.IO.Path.Combine(folder,"Gallery.png"));
                view.TestClick("nextSheet");view.Snapshot(System.IO.Path.Combine(folder,"Originals.png"));
                view.TestClick("nextSheet");view.TestClick("page2");
                view.Snapshot(System.IO.Path.Combine(folder,"Friends.png"));
                view.TestClick("service1");
                view.Snapshot(System.IO.Path.Combine(folder,"Discord.png"));
                view.TestClick("testArrival");
                app.Engine.Sample.Tick(2,2,true);
                app.Engine.Tick(view.PreviewRect,false,Screen.PrimaryScreen);
                view.TestClick("effects");view.Snapshot(System.IO.Path.Combine(folder,"Effects.png"));
                view.TestClick("closeFx");
                app.Engine.Sample.Clear();
                view.TestClick("camera");
                view.Snapshot(System.IO.Path.Combine(folder,"Camera.png"));
                view.ChangePage(true);view.Snapshot(System.IO.Path.Combine(folder,"Settings.png"));
            }
            return 0;
        }
        static int CheckDesktop() {
            var before=Backdrop();
            IntPtr wall=IntPtr.Zero;
            Point[] centres=ShellIcons.Read(out _,out int size);
            var view=Screen.PrimaryScreen;
            Rectangle bounds=view.Bounds;
            bool covered=DesktopLayer.Covered(view);
            Console.WriteLine("Screen "+bounds+" covered="+covered+" icons="+centres.Length);
            var parent=DesktopLayer.FindSurface(out var iconHost);
            Console.WriteLine("Wallpaper parent "+Win.ClassName(parent)+" "+parent+", icons "+Win.ClassName(iconHost)+" "+iconHost);
            Assert(Win.Child(iconHost,"SHELLDLL_DefView")!=IntPtr.Zero,"Missing desktop view");
            using(var painter=new Painter())
            using(var field=new IconField(painter.Gpu,bounds))
            using(var layer=new DesktopLayer(bounds,parent,iconHost))
            using(var target=painter.Gpu.Target(1280,720,layer.Handle)) {
                wall=layer.Handle;
                field.Set(centres,size);
                var anim=new Motion(16f/9f);
                var clock=Stopwatch.StartNew();
                int rendered=0,presented=0;
                for(int i=0;i<42;i++) {
                    anim.Advance("Horizon",.04,clock.Elapsed.TotalSeconds,16f/9f,null,field);
                    painter.Draw(target,"Horizon",anim.Values,field);
                    if(painter.Gpu.Present(target,true))presented++;
                    if(i==0)layer.Reveal();
                    if(i==2)Console.WriteLine("Visible="+Win.IsWindowVisible(wall)+" attached="+layer.Attached+" host="+Win.GetParent(wall));
                    Assert(layer.Attached&&Win.IsWindowVisible(wall),"Child not visible");
                    Application.DoEvents();
                    rendered++;
                    Thread.Sleep(29);
                }
                Console.WriteLine("Desktop frames="+rendered+", DXGI accepted="+presented+", elapsed "+clock.ElapsedMilliseconds+"ms");
            }
            Application.DoEvents();
            var after=ShellIcons.Read(out _,out int size2);
            bool same=new IconSnapshot(centres,size).Same(new IconSnapshot(after,size2));
            Console.WriteLine("Positions unchanged="+same+"; wallpaper setting unchanged="+Equals(Backdrop(),before)+"; layer gone="+!Win.IsWindow(wall));
            Assert(!Win.IsWindow(wall)&&Equals(Backdrop(),before),"Cleanup failed");
            return 0;
        }
    }
}
#endif
