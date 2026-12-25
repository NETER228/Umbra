using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Umbra
{
    internal static partial class Win
    {
        public const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
        public const uint HWND_BOTTOM = 1, SWP_NOACTIVATE = 16, SWP_SHOWWINDOW = 64;
        public const int WM_DISPLAYCHANGE = 0x7e, WM_NCHITTEST = 0x84, WM_MOUSEACTIVATE = 0x21;
        public delegate bool EnumProc(IntPtr h, IntPtr lp);
        [StructLayout(LayoutKind.Sequential)] public struct RECT {
            public int Left, Top, Right, Bottom;
            public Rectangle Bounds => Rectangle.FromLTRB(Left,Top,Right,Bottom);
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls,string title);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder cls, int size);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb,IntPtr lp);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h,uint what);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h,int code);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out RECT r);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h,out RECT r);
        [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h,ref Point p);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h,ref Point p);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] public static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr wp,IntPtr lp,uint flags,uint timeout,out IntPtr result);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern bool PostMessage(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int kind);
        [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr dpi);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,uint which,out int v,int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,uint which,out RECT rect,int size);
        public static string ClassName(IntPtr h) {
            var s=new StringBuilder(128); GetClassName(h,s,s.Capacity); return s.ToString();
        }
        public static IntPtr Child(IntPtr h,string cls) =>
            h == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(h,IntPtr.Zero,cls,null);
        public static IntPtr ShellHost() {
            IntPtr host=IntPtr.Zero;
            EnumWindows((h,l) => {
                if (Child(h,"SHELLDLL_DefView")!=IntPtr.Zero && (ClassName(h)=="Progman" || ClassName(h)=="WorkerW")) {host=h;return false;}
                return true;
            },IntPtr.Zero);
            return host;
        }
        public static IntPtr DesktopList() => Child(Child(ShellHost(),"SHELLDLL_DefView"),"SysListView32");
        public static void SetDpi() {
            try { SetProcessDpiAwarenessContext(new IntPtr(-4)); }
            catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
        }
    }

    // Only read-only COM calls. The shell supplies PIDLs which are freed immediately.
    // No directory enumeration or file names are needed for desktop interactions.
    internal static unsafe class ShellIcons
    {
        [StructLayout(LayoutKind.Explicit,Size=24)]
        private struct Variant {
            [FieldOffset(0)] public ushort kind;
            [FieldOffset(8)] public int number;
        }
        static IntPtr Slot(IntPtr ptr,int i) => (*(IntPtr**)ptr)[i];
        static void Release(IntPtr p) {
            if(p!=IntPtr.Zero)((delegate* unmanaged[Stdcall]<IntPtr,uint>)Slot(p,2))(p);
        }
        static IntPtr Query(IntPtr ptr,string iid) {
            Guid g = new Guid(iid);
            IntPtr r = IntPtr.Zero;
            int hr=((delegate* unmanaged[Stdcall]<IntPtr,Guid*,IntPtr*,int>)Slot(ptr,0))(ptr,&g,&r);
            Marshal.ThrowExceptionForHR(hr);
            return r;
        }
        [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid cls,IntPtr outer,uint context,ref Guid iid,out IntPtr result);
        public static Point[] Read(out int pitch,out int size) {
            var list=Win.DesktopList();
            pitch=0; size=0;
            if(list==IntPtr.Zero || !Win.IsWindowVisible(list))return Array.Empty<Point>();
            var origin=new Point();
            Win.ClientToScreen(list,ref origin);
            IntPtr windows=IntPtr.Zero,dispatch=IntPtr.Zero,service=IntPtr.Zero,browser=IntPtr.Zero,view=IntPtr.Zero,folder=IntPtr.Zero;
            try {
                var cls=new Guid("9ba05972-f6a8-11cf-a442-00a0c90a8f39");
                var iid=new Guid("85cb6900-4d95-11cf-960c-0080c7f4ee85");
                Marshal.ThrowExceptionForHR(CoCreateInstance(ref cls,IntPtr.Zero,5,ref iid,out windows));
                var loc = new Variant{kind=3,number=0};
                var root = new Variant();
                int hwnd=0;
                var find=(delegate* unmanaged[Stdcall]<IntPtr,Variant*,Variant*,int,int*,int,IntPtr*,int>)Slot(windows,15);
                Marshal.ThrowExceptionForHR(find(windows,&loc,&root,8,&hwnd,1,&dispatch));
                if (dispatch==IntPtr.Zero)return Array.Empty<Point>();
                service=Query(dispatch,"6d5140c1-7436-11ce-8034-00aa006009fa");
                var sid=new Guid("4c96be40-915c-11cf-99d3-00aa004ae837");
                iid=new Guid("000214e2-0000-0000-c000-000000000046");
                var qs=(delegate* unmanaged[Stdcall]<IntPtr,Guid*,Guid*,IntPtr*,int>)Slot(service,3);
                Marshal.ThrowExceptionForHR(qs(service,&sid,&iid,&browser));
                var getView=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr*,int>)Slot(browser,15);
                Marshal.ThrowExceptionForHR(getView(browser,&view));
                folder=Query(view,"cde725b0-ccc9-4519-917e-325d72fab4ce");
                int count=0;
                var getCount=(delegate* unmanaged[Stdcall]<IntPtr,uint,int*,int>)Slot(folder,7);
                Marshal.ThrowExceptionForHR(getCount(folder,2,&count));
                Point spacing=new Point();
                var getSpacing=(delegate* unmanaged[Stdcall]<IntPtr,Point*,int>)Slot(folder,12);
                getSpacing(folder,&spacing);
                pitch=spacing.X>0?spacing.X:75;
                var iconSize=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\Shell\Bags\1\Desktop","IconSize",48);
                size=iconSize is int n && n>=16 && n<=256?n:48;
                uint dpi=Win.GetDpiForWindow(list);
                size=(int)Math.Round(size * (dpi==0?96:dpi)/96.0);
                var getItem=(delegate* unmanaged[Stdcall]<IntPtr,int,IntPtr*,int>)Slot(folder,6);
                var getPos=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,Point*,int>)Slot(folder,11);
                var points=new List<Point>();
                for(int i=0;i<Math.Min(2048,count);i++) {
                    IntPtr id=IntPtr.Zero;
                    if(getItem(folder,i,&id)!=0 || id==IntPtr.Zero) continue;
                    try{
                        Point pt=new Point();
                        if(getPos(folder,id,&pt)==0) {
                            pt.Offset(origin.X+size/2,origin.Y+size/2);
                            points.Add(pt);
                        }
                    }finally{Marshal.FreeCoTaskMem(id);}
                }
                return points.ToArray();
            } finally {
                Release(folder);Release(view);Release(browser);Release(service);Release(dispatch);Release(windows);
            }
        }
    }
}
