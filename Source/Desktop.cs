using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using Microsoft.Win32;

namespace Umbra
{
    internal sealed class IconSnapshot
    {
        public readonly Point[] Points;
        public readonly int Size;
        public readonly bool Error;
        public static readonly IconSnapshot Empty = new IconSnapshot(Array.Empty<Point>(),48);
        public IconSnapshot(Point[] points,int size,bool error=false) {Points=points;Size=size;Error=error;}
        public bool Same(IconSnapshot other) {
            if(other.Error!=Error||other.Size!=Size||other.Points.Length!=Points.Length)return false;
            for(int i=0;i<Points.Length;i++)if(other.Points[i]!=Points[i])return false;
            return true;
        }
    }

    // Keep Explorer COM round trips off the UI/rendering thread. Single-slot mailbox.
    internal sealed class IconReader : IDisposable
    {
        readonly AutoResetEvent signal=new AutoResetEvent(false);
        readonly Thread worker;
        volatile bool stopping;
        volatile IconSnapshot latest=IconSnapshot.Empty;
        public IconSnapshot Latest=>latest;
        public IconReader(){
            worker=new Thread(Read){IsBackground=true,Name="Umbra - desktop positions"};
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }
        void Read() {
            while(true){
                signal.WaitOne();if(stopping)return;
                IconSnapshot snap;
                try {
                    var p=ShellIcons.Read(out _,out var size);
                    snap=new IconSnapshot(p,size);
                }catch(Exception){snap=new IconSnapshot(Array.Empty<Point>(),48,true);}
                if(!snap.Same(latest))latest=snap;
            }
        }
        public void Request(){if(!stopping)signal.Set();}
        public void Dispose(){
            stopping=true;signal.Set();if(worker.Join(140))signal.Dispose();
        }
    }

    internal sealed class DesktopLayer : NativeWindow,IDisposable
    {
        public readonly Rectangle Bounds;
        public readonly IntPtr ParentHandle;
        public readonly IntPtr IconHost;
        readonly IntPtr iconView;
        [DllImport("user32.dll")]
        static extern bool SetLayeredWindowAttributes(IntPtr window,uint key,byte alpha,uint flags);
        public bool Attached=>Handle!=IntPtr.Zero && Win.IsWindow(Handle) && Win.GetParent(Handle)==ParentHandle &&
            Win.IsWindow(ParentHandle) && Win.IsWindow(IconHost) &&
            (iconView==IntPtr.Zero || Win.GetParent(iconView)==ParentHandle);
        public DesktopLayer(Rectangle bounds,IntPtr parent,IntPtr host) {
            Bounds=bounds;ParentHandle=parent;IconHost=host;
            if(parent==host)iconView=Win.Child(host,"SHELLDLL_DefView");
            if(parent==host && iconView==IntPtr.Zero)throw new InvalidOperationException("Слой значков недоступен.");
            Point pos=bounds.Location;
            if(!Win.ScreenToClient(parent,ref pos))throw new InvalidOperationException("Не удаётся определить координаты экрана.");
            var cp=new CreateParams {
                Caption="Umbra.Surface",Parent=parent,ClassStyle=0,
                X=pos.X,Y=pos.Y,Width=bounds.Width,Height=bounds.Height,
                Style=0x46000000,ExStyle=0x080000a0 | (parent==host?0x80000:0)
            };
            CreateHandle(cp);
            if(!Attached || (parent==host && !SetLayeredWindowAttributes(Handle,0,255,2))){
                Dispose();
                throw new InvalidOperationException("Windows не создала фоновое окно.");
            }
        }
        public void Reveal() {
            if(!Attached)return;
            Point p=Bounds.Location;Win.ScreenToClient(ParentHandle,ref p);
            if(!Win.SetWindowPos(Handle,iconView,p.X,p.Y,Bounds.Width,Bounds.Height,Win.SWP_NOACTIVATE|Win.SWP_SHOWWINDOW))
                throw new InvalidOperationException("Не удалось показать обои под значками.");
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==Win.WM_NCHITTEST){m.Result=new IntPtr(-1);return;}
            if(m.Msg==Win.WM_MOUSEACTIVATE){m.Result=new IntPtr(3);return;}
            if(m.Msg==20){m.Result=new IntPtr(1);return;}
            base.WndProc(ref m);
        }
        public void Dispose(){if(Handle!=IntPtr.Zero)DestroyHandle();}
        // This is an Explorer implementation detail. If the expected structure
        // is missing, never fall back to a normal borderless top-level window.
        public static IntPtr FindSurface(out IntPtr iconHost) {
            var prog=Win.FindWindow("Progman",null);
            if(prog==IntPtr.Zero)throw new InvalidOperationException("Проводник Windows не отвечает.");
            Win.GetWindowThreadProcessId(prog,out uint shellPid);
            for(int attempt=0;attempt<4;attempt++){
                if(attempt>0){
                    IntPtr wp=new IntPtr(attempt==3?0:13);
                    IntPtr lp=new IntPtr(attempt==2?1:0);
                    Win.SendMessageTimeout(prog,0x052c,wp,lp,2,900,out _);
                }
                iconHost=Win.ShellHost();
                if(iconHost==IntPtr.Zero)continue;
                // Modern Explorer may put the wallpaper WorkerW inside Progman.
                var candidate=Win.Child(prog,"WorkerW");
                if(iconHost==prog && ValidParent(candidate,shellPid)){
                    // Raised desktop: Progman has no redirection bitmap. Compose a
                    // layered sibling between the icon view and the wallpaper.
                    if((Win.GetWindowLong(prog,Win.GWL_EXSTYLE)&0x200000)!=0 &&
                       (Win.GetWindowLong(Win.Child(prog,"SHELLDLL_DefView"),Win.GWL_EXSTYLE)&0x80000)!=0)
                        return prog;
                    return candidate;
                }
                var after=iconHost;
                while((after=Win.FindWindowEx(IntPtr.Zero,after,"WorkerW",null))!=IntPtr.Zero){
                    if(ValidParent(after,shellPid))return after;
                }
            }
            throw new InvalidOperationException("В Проводнике нет отдельного слоя под значками. Проверьте, включён ли показ фона рабочего стола.");
        }
        static bool ValidParent(IntPtr h,uint shellPid) {
            if(h==IntPtr.Zero||!Win.IsWindowVisible(h)||Win.Child(h,"SHELLDLL_DefView")!=IntPtr.Zero)return false;
            Win.GetWindowThreadProcessId(h,out uint pid);
            if(pid!=shellPid||!Win.GetWindowRect(h,out var r))return false;
            Rectangle area=SystemInformation.VirtualScreen;
            Rectangle b=r.Bounds;b.Inflate(2,2);
            return b.Contains(area);
        }
        static double Area(Rectangle r)=>r.Width*(double)r.Height;
        public static bool Covered(Screen screen)=>Covered(screen.WorkingArea,Win.ShellHost());
        public static bool Covered(Rectangle area,IntPtr stop) {
            double total=Area(area);
            if(total<1)return false;
            // Rectangles not yet covered by opaque, visible windows on this desktop.
            List<Rectangle> gaps=new List<Rectangle>{area};
            Win.EnumWindows((h,lp)=>{
                if(h==stop)return false;
                if(!Win.IsWindowVisible(h)||Win.IsIconic(h))return true;
                string cls=Win.ClassName(h);
                if(cls=="Progman"||cls=="WorkerW"||cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd")return true;
                int ex=Win.GetWindowLong(h,Win.GWL_EXSTYLE);
                if((ex&0x80020)!=0)return true;
                if(Win.DwmGetWindowAttribute(h,14,out int cloaked,4)>=0 && cloaked!=0)return true;
                if(Win.DwmGetWindowAttribute(h,9,out Win.RECT wr,16)<0 && !Win.GetWindowRect(h,out wr))return true;
                Rectangle window=wr.Bounds;
                if(window.Width<42 || window.Height<42 || !window.IntersectsWith(area))return true;
                for(int i=gaps.Count-1;i>=0;i--){
                    var g=gaps[i];var r=Rectangle.Intersect(g,window);
                    if(r.IsEmpty||r.Width<1||r.Height<1)continue;
                    gaps.RemoveAt(i);
                    if(r.Top>g.Top)gaps.Add(Rectangle.FromLTRB(g.Left,g.Top,g.Right,r.Top));
                    if(r.Bottom<g.Bottom)gaps.Add(Rectangle.FromLTRB(g.Left,r.Bottom,g.Right,g.Bottom));
                    if(r.Left>g.Left)gaps.Add(Rectangle.FromLTRB(g.Left,r.Top,r.Left,r.Bottom));
                    if(r.Right<g.Right)gaps.Add(Rectangle.FromLTRB(r.Right,r.Top,g.Right,r.Bottom));
                }
                return gaps.Count>0 && gaps.Count<256;
            },IntPtr.Zero);
            double remain=0;
            foreach(var r in gaps)remain+=Area(r);
            return remain/total<.018;
        }
    }
}
