using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;

namespace Umbra
{
    internal sealed class MovieError : InvalidOperationException {
        public MovieError(string message):base(message){}
    }
    // One decoder for all desktop surfaces. A separate preview can pause independently.
    internal sealed class Movie : IDisposable
    {
        public readonly string FileName;
        public readonly GraphicsDevice.Texture Frame;
        readonly Process decoder;
        readonly Thread reader;
        readonly byte[] pixels;
        readonly AutoResetEvent free=new AutoResetEvent(true),ready=new AutoResetEvent(false);
        volatile bool stop,failed;
        double elapsed;
        public const int Rate=24;
        public static bool Supported(string path)=>
            new[]{".mp4",".m4v",".mov",".webm",".mkv",".gif",".avi"}.Contains(Path.GetExtension(path).ToLowerInvariant());
        static string FindDecoder(){
            var dirs=new[]{Application.StartupPath}.Concat((Environment.GetEnvironmentVariable("PATH")??"").Split(';'));
            foreach(string d in dirs){
                var dir=d.Trim().Trim('"');
                if(!Path.IsPathRooted(dir))continue;
                var exe=Path.Combine(dir,"ffmpeg.exe");
                if(File.Exists(exe))return exe;
            }
            throw new MovieError("Для своих обоев установите FFmpeg или положите ffmpeg.exe рядом с Umbra.exe.");
        }
        public Movie(GraphicsDevice gpu,string file,int width,int height){
            if(!Supported(file)||!File.Exists(file)||file.Contains("\"")||!Path.IsPathRooted(file))
                throw new MovieError("Выберите доступный видеофайл или GIF на компьютере.");
            FileName=file;
            double scale=Math.Min(1,1920.0/Math.Max(width,height));
            int w=Math.Max(2,(int)(width*scale)&~1),h=Math.Max(2,(int)(height*scale)&~1);
            pixels=new byte[w*h*4];
            var info=new ProcessStartInfo(FindDecoder(),
                "-nostdin -loglevel error -threads 3 -protocol_whitelist file -format_whitelist mov,mp4,m4a,3gp,3g2,mj2,matroska,webm,gif,avi "+
                "-stream_loop -1 -i \""+file+"\" -map 0:v:0 -an -sn -dn -filter_threads 2 "+
                $"-vf fps={Rate},scale={w}:{h}:force_original_aspect_ratio=increase,crop={w}:{h} -pix_fmt bgra -f rawvideo pipe:1"){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
            };
            try{
                decoder=Process.Start(info);
                decoder.BeginErrorReadLine();
                reader=new Thread(Read){IsBackground=true,Name="Umbra media"};
                reader.Start();
                if(!ready.WaitOne(4500)||failed)throw new MovieError("Не удалось прочитать анимацию. Проверьте формат и целостность файла.");
                Frame=gpu.Data(w,h,pixels,bgra:true);
                free.Set();
            }catch(System.ComponentModel.Win32Exception){
                Dispose();throw new MovieError("Не удалось запустить FFmpeg. Проверьте установку.");
            }catch{Dispose();throw;}
        }
        void Read(){
            try{
                var pipe=decoder.StandardOutput.BaseStream;
                while(free.WaitOne()&&!stop){
                    int offset=0;
                    while(offset<pixels.Length){
                        int n=pipe.Read(pixels,offset,pixels.Length-offset);
                        if(n==0)throw new EndOfStreamException();
                        offset+=n;
                    }
                    ready.Set();
                }
            }catch(Exception){failed=true;ready.Set();}
        }
        public void Advance(GraphicsDevice gpu,double dt){
            if(failed)throw new MovieError("Чтение обоев прервано. Проверьте доступность файла.");
            elapsed=Math.Min(elapsed+dt,2.0/Rate);
            if(elapsed<1.0/Rate||!ready.WaitOne(0))return;
            elapsed-=1.0/Rate;
            gpu.UpdateField(Frame,pixels);
            free.Set();
        }
        public void Dispose(){
            stop=true;free.Set();
            try{if(decoder!=null&&!decoder.HasExited)decoder.Kill();}catch(InvalidOperationException){}
            if(reader==null||!reader.IsAlive||reader.Join(500)){free.Dispose();ready.Dispose();}
            decoder?.Dispose();Frame?.Dispose();
        }
    }
}
