#if DIAGNOSTICS
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Diagnostics;
namespace Umbra
{
    // Optional presentation export. Windows Media Foundation encodes frames
    // rendered by the same shaders as the live program. One video stream only.
    internal static unsafe class Film
    {
        [DllImport("mfplat.dll")]static extern int MFStartup(int version,int flags);
        [DllImport("mfplat.dll")]static extern int MFShutdown();
        [DllImport("mfplat.dll")]static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mfplat.dll")]static extern int MFCreateSample(out IntPtr sample);
        [DllImport("mfplat.dll")]static extern int MFCreateMemoryBuffer(int bytes,out IntPtr buffer);
        [DllImport("mfreadwrite.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        static extern int MFCreateSinkWriterFromURL(string file,IntPtr stream,IntPtr attributes,out IntPtr writer);
        [DllImport("mfreadwrite.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        static extern int MFCreateSourceReaderFromURL(string file,IntPtr attributes,out IntPtr reader);
        static void Ok(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
        static IntPtr Fn(IntPtr p,int slot)=>(*(IntPtr**)p)[slot];
        static void Free(IntPtr p){if(p!=IntPtr.Zero)Marshal.Release(p);}
        static int Call(IntPtr p,int slot)=>((delegate* unmanaged[Stdcall]<IntPtr,int>)Fn(p,slot))(p);
        static void U32(IntPtr type,string key,int value) {
            var id=new Guid(key);
            Ok(((delegate* unmanaged[Stdcall]<IntPtr,Guid*,int,int>)Fn(type,21))(type,&id,value));
        }
        static void Pair(IntPtr type,string key,int hi,int lo) {
            var id=new Guid(key);
            Ok(((delegate* unmanaged[Stdcall]<IntPtr,Guid*,long,int>)Fn(type,22))(type,&id,((long)hi<<32)|(uint)lo));
        }
        static void Identifier(IntPtr type,string key,string text) {
            var id=new Guid(key);var value=new Guid(text);
            Ok(((delegate* unmanaged[Stdcall]<IntPtr,Guid*,Guid*,int>)Fn(type,24))(type,&id,&value));
        }
        static void Format(IntPtr type,int w,int h,int fps,bool compressed){
            Identifier(type,"48eba18e-f8c9-4687-bf11-0a74c9f96a8f","73646976-0000-0010-8000-00aa00389b71");
            Identifier(type,"f7e34c9a-42e8-4714-b74b-cb29d72c35e5",compressed?"34363248-0000-0010-8000-00aa00389b71":"3231564e-0000-0010-8000-00aa00389b71");
            U32(type,"e2724bb8-e676-4806-b4b2-a8d6efb44ccd",2);
            Pair(type,"1652c33d-d6b2-4012-b834-72030849a37d",w,h);
            Pair(type,"c459a2e8-3d2c-4e44-b132-fee5156c7bb0",fps,1);
            Pair(type,"c6376a1e-8d0a-4027-be45-6d9a0ad39bb6",1,1);
            if(compressed)U32(type,"20332624-fb0d-4d9e-bd0d-cbf6786c102e",w>=1920?12000000:7200000);
        }
        static int Y(byte* p)=>16+((47*p[2]+157*p[1]+16*p[0]+128)>>8);
        static void Pack(Bitmap img,byte* dest){
            int w=img.Width,h=img.Height;
            var bits=img.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            try {
                for(int y=0;y<h;y+=2) {
                    byte* luma=dest+y*w, chroma=dest+(h+y/2)*w;
                    byte* a=(byte*)bits.Scan0+bits.Stride*y;
                    byte* b=a+bits.Stride;
                    for(int x=0;x<w;x+=2,a+=8,b+=8){
                        luma[x]=(byte)Y(a);luma[x+1]=(byte)Y(a+4);
                        luma[x+w]=(byte)Y(b);luma[x+w+1]=(byte)Y(b+4);
                        int red=a[2]+a[6]+b[2]+b[6],green=a[1]+a[5]+b[1]+b[5],blue=a[0]+a[4]+b[0]+b[4];
                        chroma[x]=(byte)(128+((-26*red-87*green+113*blue+512)>>10));
                        chroma[x+1]=(byte)(128+((112*red-102*green-10*blue+512)>>10));
                    }
                }
            }finally{img.UnlockBits(bits);}
        }
        static void Write(IntPtr sink,int stream,Bitmap image,int index,int fps) {
            int length=image.Width*image.Height*3/2;
            IntPtr sample=IntPtr.Zero,buf=IntPtr.Zero;
            try {
                Ok(MFCreateSample(out sample));Ok(MFCreateMemoryBuffer(length,out buf));
                byte* dest=null;
                Ok(((delegate* unmanaged[Stdcall]<IntPtr,byte**,int*,int*,int>)Fn(buf,3))(buf,&dest,null,null));
                try{Pack(image,dest);}finally{Ok(Call(buf,4));}
                Ok(((delegate* unmanaged[Stdcall]<IntPtr,int,int>)Fn(buf,6))(buf,length));
                Ok(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int>)Fn(sample,42))(sample,buf));
                long begin=10000000L*index/fps,end=10000000L*(index+1)/fps;
                Ok(((delegate* unmanaged[Stdcall]<IntPtr,long,int>)Fn(sample,36))(sample,begin));
                Ok(((delegate* unmanaged[Stdcall]<IntPtr,long,int>)Fn(sample,38))(sample,end-begin));
                Ok(((delegate* unmanaged[Stdcall]<IntPtr,int,IntPtr,int>)Fn(sink,6))(sink,stream,sample));
            }finally{Free(sample);Free(buf);}
        }
        static int Verify(string path) {
            Ok(MFCreateSourceReaderFromURL(path,IntPtr.Zero,out var reader));
            try {
                int count=0;long stamp=0; 
                var read=(delegate* unmanaged[Stdcall]<IntPtr,int,int,int*,int*,long*,IntPtr*,int>)Fn(reader,9);
                while(count<100000){
                    IntPtr sample=IntPtr.Zero;
                    int flags=0;long t=0;
                    Ok(read(reader,-4,0,null,&flags,&t,&sample));
                    if(sample!=IntPtr.Zero){
                        if(t<stamp)throw new InvalidDataException("Video timing");
                        stamp=t;count++;Free(sample);
                    }
                    if((flags&2)!=0)break;
                    if((flags&1)!=0)throw new InvalidDataException("Video stream");
                }
                Console.WriteLine("Decoded "+count+" frames, last PTS "+(stamp/10000000.0).ToString("F3"));
                return count;
            }finally{Free(reader);}
        }
        public static int Export(string[] args) {
            string path=Path.GetFullPath(args[1]);
            int seconds=args.Length>2?int.Parse(args[2]):12;
            int w=args.Length>3?int.Parse(args[3]):1280,h=w*9/16;
            int fps=args.Length>4?int.Parse(args[4]):30;
            if(File.Exists(path))throw new IOException("Please use a new file name.");
            if(w%32!=0||w>3840||w<320||seconds>90||seconds<1||fps<=0||fps>60)throw new ArgumentException();
            Ok(MFStartup(0x00020070,0));
            try {
                var timer=Stopwatch.StartNew();
                IntPtr sink=IntPtr.Zero,input=IntPtr.Zero,output=IntPtr.Zero;
                try {
                    Ok(MFCreateSinkWriterFromURL(path,IntPtr.Zero,IntPtr.Zero,out sink));
                    Ok(MFCreateMediaType(out output));Format(output,w,h,fps,true);
                    int stream=0;
                    Ok(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int*,int>)Fn(sink,3))(sink,output,&stream));
                    Ok(MFCreateMediaType(out input));Format(input,w,h,fps,false);
                    Ok(((delegate* unmanaged[Stdcall]<IntPtr,int,IntPtr,IntPtr,int>)Fn(sink,4))(sink,stream,input,IntPtr.Zero));
                    Ok(Call(sink,5));
                    using(var painter=new Painter())
                    using(var target=painter.Gpu.Target(w,h,IntPtr.Zero))
                    using(var image=new Bitmap(w,h,PixelFormat.Format32bppRgb)){
                        bool tour=args.Length>5&&args[5]=="tour";
                        var scenes=new[]{"Horizon"};
                        bool pointer=args.Length>5&&args[5]=="pointer";
                        if(pointer||tour)scenes=Scene.Library.Skip(20).Concat(Scene.Library.Take(20)).Select(s=>s.Id).ToArray();
                        int last=-1;
                        Motion move=null;
                        Cue demo=null;
                        for(int i=0;i<seconds*fps;i++){
                            double stamp=(double)i/fps;
                            double section=seconds/(double)scenes.Length;
                            int shot=tour||pointer?Math.Min(scenes.Length-1,(int)(stamp/section)):0;
                            string name=scenes[shot];
                            double t=stamp-shot*section;
                            if(last!=shot){
                                last=shot;
                                move=new Motion((float)w/h,5);
                                demo=new Cue((shot%2==0?Service.Steam:Service.Discord),shot%3==0?"NeTeR":shot%3==1?"Искра":"Nova",0,true);
                            }
                            var pos=new PointF((float)(.52*Math.Sin(1.37*t-.93)),(float)(.242*Math.Sin(2.1*t+.4)));
                            if(name=="Atrium"||name=="Aero")pos.Y-=.166f;
                            move.Advance(name,1.0/fps,t+5.0,(float)w/h,pos,null);
                            if(tour||pointer){
                                double fade=Math.Max(0,Math.Min(1,Math.Min(t,section-t)*6.0));
                                move.Values[9]=(float)(fade*fade*(3-2*fade));
                                move.Values[8]=!pointer&&(shot==0||name=="Abyss")?1:0;
                            }
                            painter.Draw(target,name,move.Values,null,tour&&t>.68?demo:null,(float)Math.Max(0,t-.68));
                            painter.Gpu.Snapshot(target,image);
                            if(pointer){
                                using(var g=Graphics.FromImage(image))
                                using(var label=new Font("Segoe UI",h*.029f,FontStyle.Bold,GraphicsUnit.Pixel))
                                using(var shade=new SolidBrush(Color.FromArgb(165,8,10,16))){
                                    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                                    float x=w*.5f+h*pos.X,y=h*(.5f-pos.Y);
                                    g.FillEllipse(shade,x-8,y-8,16,16);
                                    g.FillEllipse(Brushes.White,x-5,y-5,10,10);
                                    string title=Scene.Library[Scene.Index(name)].Title;
                                    g.FillRectangle(shade,28,h-69,g.MeasureString(title,label).Width+30,43);
                                    g.DrawString(title,label,Brushes.White,43,h-62);
                                }
                            }
                            Write(sink,stream,image,i,fps);
                        }
                    }
                    Ok(Call(sink,11));
                } finally {Free(sink);Free(input);Free(output);}
                Console.WriteLine("Encoded in "+timer.ElapsedMilliseconds+"ms");
                if(Verify(path)!=seconds*fps)throw new InvalidDataException("Frame count");
                return 0;
            }finally{MFShutdown();}
        }
    }
}
#endif
