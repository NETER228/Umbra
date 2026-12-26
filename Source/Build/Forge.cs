// Compiles our HLSL using the Windows compiler and draws the icon from curves.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;

internal static unsafe class Forge
{
    [DllImport("d3dcompiler_47.dll",CallingConvention=CallingConvention.StdCall,ExactSpelling=true,CharSet=CharSet.Ansi)]
    static extern int D3DCompile(byte[] code,IntPtr length,string sourceName,IntPtr defines,IntPtr include,
        string entry,string profile,uint flags,uint reserved,out IntPtr blob,out IntPtr error);
    static byte[] Blob(IntPtr p) {
        if(p==IntPtr.Zero)return Array.Empty<byte>();
        var getData=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr>)(*(IntPtr**)p)[3];
        var getLength=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr>)(*(IntPtr**)p)[4];
        byte[] bytes=new byte[getLength(p).ToInt32()];
        Marshal.Copy(getData(p),bytes,0,bytes.Length);
        Marshal.Release(p);
        return bytes;
    }
    static void Shader(string file,string raw,string entry,string type,string dest) {
        var bytes=Encoding.UTF8.GetBytes(raw);
        string tag=dest+".stamp";
        string stamp;
        using(var sha=System.Security.Cryptography.SHA256.Create())
            stamp=entry+" "+type+" "+Convert.ToBase64String(sha.ComputeHash(bytes));
        if(File.Exists(dest)&&File.Exists(tag)&&File.ReadAllText(tag)==stamp)return;
        int hr = D3DCompile(bytes,(IntPtr)bytes.Length,file,IntPtr.Zero,IntPtr.Zero,entry,type,1u<<15,0,out var result,out var errors);
        var message=Encoding.UTF8.GetString(Blob(errors)).TrimEnd('\0','\r','\n');
        if(message.Length>0) Console.WriteLine(message);
        if(hr<0)throw new InvalidOperationException("Shader "+file+" / "+entry);
        File.WriteAllBytes(dest,Blob(result));
        File.WriteAllText(tag,stamp);
    }
    static byte[] Logo(int size) {
        using(var b=new Bitmap(size,size,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(b))using(var stream=new MemoryStream()) {
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.ScaleTransform(size/256f,size/256f);
            g.TranslateTransform(128,128);
            g.RotateTransform(-21);
            using(var baseBrush=new SolidBrush(Color.FromArgb(22,18,23)))
            using(var halo=new LinearGradientBrush(new Point(-70,-92),new Point(76,88),Color.FromArgb(255,230,173),Color.FromArgb(250,91,36)))
            using(var ring=new Pen(halo,size<32?18:13)){
                g.FillEllipse(baseBrush,-95,-95,190,190);
                g.DrawEllipse(ring,-87,-87,174,174);
                using(var shape=new GraphicsPath()){
                    shape.AddBezier(-130,-11,-51,35,75,38,130,-14);
                    shape.AddBezier(130,-14,116,61,-85,74,-130,-11);
                    g.FillPath(halo,shape);
                }
                g.DrawLine(ring,-116,1,-90,-8);
                g.DrawLine(ring,86,-10,116,-1);
                g.FillEllipse(halo,56,-99,32,32);
            }
            b.Save(stream,ImageFormat.Png);
            return stream.ToArray();
        }
    }
    static void Icon(string file) {
        var sizes=new[]{16,20,24,32,40,48,64,96,128,256};
        byte[][] data=sizes.Select(Logo).ToArray();
        using(var output = new BinaryWriter(File.Create(file))) {
            output.Write((ushort)0);output.Write((ushort)1);output.Write((ushort)data.Length);
            int offset=6+16*data.Length;
            for(int i=0;i<data.Length;i++){
                output.Write((byte)sizes[i]);output.Write((byte)sizes[i]);output.Write((ushort)0);
                output.Write((ushort)1); output.Write((ushort)32);
                output.Write(data[i].Length); output.Write(offset);offset+=data[i].Length;
            }
            foreach(var b in data)output.Write(b);
        }
    }
    static int Main(string[] args) {
        try{
            var output=args[0];
            Directory.CreateDirectory(output);
            Icon(Path.Combine(output,"Umbra.ico"));
            var common=File.ReadAllText(@"Art\Common.hlsli");
            var suffix=File.ReadAllText(@"Art\Finish.hlsli");
            Shader("Fullscreen",File.ReadAllText(@"Art\Fullscreen.hlsl"),"vs","vs_5_0",Path.Combine(output,"vs.cso"));
            string mesh=common+"\n#line 1 \"Fabric.hlsl\"\n"+File.ReadAllText(@"Art\Fabric.hlsl");
            Shader("Fabric",mesh,"weave","vs_5_0",Path.Combine(output,"Fabric.vs.cso"));
            Shader("Fabric",mesh,"shade","ps_5_0",Path.Combine(output,"Fabric.ps.cso"));
            foreach(string path in Directory.GetFiles(@"Art","*.scene").OrderBy(p=>p)){
                string name=Path.GetFileNameWithoutExtension(path);
                string body=File.ReadAllText(path);
                if(name=="Nimbus"||name=="Storm"||name=="Beacons")
                    body=File.ReadAllText(@"Art\Atmosphere.hlsli")+"\n"+body;
                if(name=="Composite")body=File.ReadAllText(@"Art\Effects.hlsli")+"\n#line 1 \"Signal.hlsli\"\n"+
                    File.ReadAllText(@"Art\Signal.hlsli")+"\n#line 1 \"Composite.scene\"\n"+body;
                string source=common+"\n#line 1 \""+name+".scene\"\n"+body+"\n#line 1 \"Finish.hlsli\"\n"+suffix;
                Shader(name,source,"ps","ps_5_0",Path.Combine(output,name+".cso"));
                if(body.Contains("float4 bake("))Shader(name,source,"bake","ps_5_0",Path.Combine(output,name+".bake.cso"));
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
