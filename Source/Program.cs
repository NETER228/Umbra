using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.Globalization;
using System.Threading;
using System.Reflection;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly:AssemblyTitle("Umbra")]
[assembly:AssemblyDescription("Живые обои для Windows")]
[assembly:AssemblyProduct("Umbra")]
[assembly:AssemblyVersion("2.1.1.0")]
[assembly:AssemblyFileVersion("2.1.1.0")]
namespace Umbra
{
    internal static partial class Program
    {
        [STAThread] static int Main(string[] args) {
            Win.SetDpi();
            System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.SystemDefault;
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            try{
#if DIAGNOSTICS
                if(args.Length>0&&args[0]=="--media")return CheckMedia(args);
                if(args.Length>0&&args[0]=="--features")return CheckFeatures(args);
                if(args.Length>0&&args[0]=="--social")return CheckSocial(args);
                if(args.Length>0&&args[0]=="--profile")return CheckProfile();
                if(args.Length>0&&args[0]=="--lifecycle")return CheckLifecycle(args);
                if(args.Length>0&&args[0]=="--film")return Film.Export(args);
                if(args.Length>0&&args[0]=="--live-test")return CheckLive(args);
                if(args.Length>0&&args[0]=="--self-test")return SelfTest(args);
                if(args.Length>0&&args[0]=="--gallery-test")return CheckGallery(args);
                if(args.Length>0&&args[0]=="--check-desktop")return CheckDesktop();
#endif
                if(args.Length>0&&args[0]=="--render")return Render(args);
                using(var mutex=new Mutex(true,@"Local\Umbra.Wallpaper.1",out bool first))
                using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Umbra.Open.1")){
                    if(!first){signal.Set();return 0;}
                    using(var app=new Studio(Options.Load(),signal))app.Run(args.Contains("--tray"));
                    GC.KeepAlive(mutex);
                }
                return 0;
            }catch(Exception e){
                Console.Error.WriteLine(e);
                if(args.Length==0||args[0]=="--tray")MessageBox.Show("Не удалось запустить Umbra.\n"+e.Message,"Umbra",MessageBoxButtons.OK,MessageBoxIcon.Error);
                return 1;
            }
        }
        static int Render(string[] args){
            var output=args[1];
            Directory.CreateDirectory(output);
            int w=args.Length>3?int.Parse(args[3]):1280,h=args.Length>4?int.Parse(args[4]):720;
            float t=args.Length>5?float.Parse(args[5],CultureInfo.InvariantCulture):5;
            int palette=args.Length>6?int.Parse(args[6]):0;
            var watch=Stopwatch.StartNew();
            using(var painter=new Painter(args.Contains("warp")))
            using(var field=new IconField(painter.Gpu,new Rectangle(0,0,1920,1080))) {
                Console.WriteLine("{0} FL {1:X4} in {2}ms",painter.Gpu.Adapter,painter.Gpu.Level,watch.ElapsedMilliseconds);
                if(args.Contains("icons")){
                    var points=ShellIcons.Read(out var pitch,out int size);
                    field.Set(points,size);
                }
                var signal=args.Contains("signal")?new Cue(args.Contains("discord")?Service.Discord:Service.Steam,"NeTeR",0,true):null;
                int effect=0,stack=0;float age=3.5f;
                foreach(var option in args){
                    if(option.StartsWith("mix="))int.TryParse(option.Substring(4),out stack);
                    if(option.StartsWith("fx="))int.TryParse(option.Substring(3),out effect);
                    if(option.StartsWith("age="))float.TryParse(option.Substring(4),NumberStyles.Float,CultureInfo.InvariantCulture,out age);
                }
                foreach(var name in painter.Names) {
                    if(args.Length>2&&args[2]!="all"&&!args[2].Split(',').Contains(name))continue;
                    watch.Restart();
                    using(var img=painter.Image(name,w,h,t,palette,field,null,signal,age,effect,stack)){
                        Console.WriteLine(name+" "+watch.ElapsedMilliseconds+"ms");
                        img.Save(Path.Combine(output,name+".png"),ImageFormat.Png);
                    }
                    if(args.Contains("bench")){
                        using(var target=painter.Gpu.Target(w,h,IntPtr.Zero)){
                            var data=Painter.Simple(w,h,t,palette);data[196]=effect;data[197]=1;data[209]=stack;
                            watch.Restart();
                            for(int i=0;i<60;i++){data[2]+=.04f;painter.Draw(target,name,data,field,signal,age);}
                            using(var bmp=painter.Gpu.Snapshot(target))Console.WriteLine("Avg "+(watch.Elapsed.TotalMilliseconds/60).ToString("F2")+" ms");
                        }
                    }
                }
            }
            return 0;
        }
    }
}
