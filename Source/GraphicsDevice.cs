using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace Umbra
{
    // A small Direct3D 11 binding for a single-pass full-screen triangle.
    // COM method indices follow ID3D11Device, ID3D11DeviceContext and DXGI 1.0.
    internal unsafe sealed partial class GraphicsDevice : IDisposable
    {
        const uint BGRA=87, RGBA=28;
        IntPtr device, context, factory, vertex, constants, wrap, clamp;
        readonly Dictionary<string,IntPtr> shaders = new Dictionary<string,IntPtr>();
        public bool Software { get; private set; }
        public string Adapter { get; private set; }
        public uint Level { get; private set; }
        [StructLayout(LayoutKind.Sequential)] struct TextureDesc {
            public uint Width, Height, Mips, ArraySize,Format,Samples,Quality,Usage,Bind,Access,Misc;
        }
        [StructLayout(LayoutKind.Sequential)] struct InitData {
            public IntPtr Data;public uint Pitch,Slice;
        }
        [StructLayout(LayoutKind.Sequential)] struct MapData {
            public IntPtr Data;public uint Pitch,Depth;
        }
        [StructLayout(LayoutKind.Sequential)] struct BufferDesc {
            public uint Bytes,Usage,Bind,Access,Misc,Stride;
        }
        [StructLayout(LayoutKind.Sequential)] struct Viewport {
            public float X,Y,W,H,Min,Max;
        }
        [StructLayout(LayoutKind.Sequential)] struct Sampler {
            public uint Filter,X,Y,Z;
            public float Bias;
            public uint Aniso,Compare;
            public float R,G,B,A,Min,Max;
        }
        [StructLayout(LayoutKind.Sequential)] struct SwapDesc {
            public uint Width,Height,Num,Denom,Format,Scan,Scaling,Samples,Quality,Usage,Buffers;
            public IntPtr Window;
            public uint Windowed,Effect,Flags;
        }
        [DllImport("d3d11.dll",ExactSpelling=true)]
        static extern int D3D11CreateDevice(IntPtr adapter,uint driver,IntPtr software,uint flags,
            IntPtr levels,uint count,uint sdk,out IntPtr dev,out uint feature,out IntPtr ctx);
        static void Check(int hr) {
            if(hr<0) throw new COMException("Direct3D 11 — 0x"+hr.ToString("X8"),hr);
        }
        static IntPtr Fn(IntPtr obj,int i) => (*(IntPtr**)obj)[i];
        static void Release(ref IntPtr p) {
            if(p!=IntPtr.Zero){
                ((delegate* unmanaged[Stdcall]<IntPtr,uint>)Fn(p,2))(p);p=IntPtr.Zero;
            }
        }
        public GraphicsDevice(bool warp=false) {
            try {
                uint level=0;
                if(warp || D3D11CreateDevice(IntPtr.Zero,1,IntPtr.Zero,32,IntPtr.Zero,0,7,out device,out level,out context)<0 || level<0xb000) {
                    Release(ref context);Release(ref device);Software=true;
                    Check(D3D11CreateDevice(IntPtr.Zero,5,IntPtr.Zero,32,IntPtr.Zero,0,7,out device,out level,out context));
                }
                Level=level;
                IntPtr dxgi=IntPtr.Zero,adapter=IntPtr.Zero,fac=IntPtr.Zero;
                try {
                    Guid gi=new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
                    Check(((delegate* unmanaged[Stdcall]<IntPtr,Guid*,IntPtr*,int>)Fn(device,0))(device,&gi,&dxgi));
                    Check(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr*,int>)Fn(dxgi,7))(dxgi,&adapter));
                    gi=new Guid("7b7166ec-21c7-44ae-b21a-c9ae321ae369");
                    Check(((delegate* unmanaged[Stdcall]<IntPtr,Guid*,IntPtr*,int>)Fn(adapter,6))(adapter,&gi,&fac));
                    factory=fac;
                    byte* info=stackalloc byte[512];
                    Check(((delegate* unmanaged[Stdcall]<IntPtr,byte*,int>)Fn(adapter,8))(adapter,info));
                    Adapter=new string((char*)info);
                } finally{ Release(ref adapter);Release(ref dxgi); }
                var d=new BufferDesc{Bytes=1024,Usage=0,Bind=4};
                IntPtr b=IntPtr.Zero;
                Check(((delegate* unmanaged[Stdcall]<IntPtr,BufferDesc*,IntPtr,IntPtr*,int>)Fn(device,3))(device,&d,IntPtr.Zero,&b));
                constants=b;
                vertex=MakeShader("vs",true);
                wrap=MakeSampler(1);
                clamp=MakeSampler(3);
                var setvs=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,uint,void>)Fn(context,11);
                setvs(context,vertex,IntPtr.Zero,0);
                ((delegate* unmanaged[Stdcall]<IntPtr,uint,void>)Fn(context,24))(context,4);
                ((delegate* unmanaged[Stdcall]<IntPtr,uint,uint,IntPtr*,void>)Fn(context,16))(context,0,1,&b);
                IntPtr* samps=stackalloc IntPtr[2]{wrap,clamp};
                ((delegate* unmanaged[Stdcall]<IntPtr,uint,uint,IntPtr*,void>)Fn(context,10))(context,0,2,samps);
            } catch {Dispose();throw;}
        }
        IntPtr MakeSampler(uint addr) {
            var s=new Sampler{Filter=0x15,X=addr,Y=addr,Z=addr,Aniso=1,Compare=1,Min=0,Max=1000};
            IntPtr p=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,Sampler*,IntPtr*,int>)Fn(device,23))(device,&s,&p));return p;
        }
        IntPtr MakeShader(string name,bool vs=false) {
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
                if(src==null)throw new FileNotFoundException(name);
                using(var reader=new BinaryReader(src)) {
                    byte[] data=reader.ReadBytes((int)src.Length);
                    IntPtr p=IntPtr.Zero;
                    fixed(byte* ptr=data) {
                        var create=(delegate* unmanaged[Stdcall]<IntPtr,byte*,IntPtr,IntPtr,IntPtr*,int>)Fn(device,vs?12:15);
                        Check(create(device,ptr,(IntPtr)data.Length,IntPtr.Zero,&p));
                    }
                    return p;
                }
            }
        }
        IntPtr Shader(string name) {
            if(!shaders.TryGetValue(name,out var p))shaders.Add(name,p=MakeShader(name));
            return p;
        }
        IntPtr Texture2D(TextureDesc d,InitData* data) {
            IntPtr p=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,TextureDesc*,InitData*,IntPtr*,int>)Fn(device,5))(device,&d,data,&p));
            return p;
        }
        IntPtr View(IntPtr tex,int slot) {
            IntPtr p=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,IntPtr*,int>)Fn(device,slot))(device,tex,IntPtr.Zero,&p));
            return p;
        }
        internal sealed class Texture : IDisposable {
            public int W,H;
            public IntPtr Resource,SRV,RTV,Chain,Staging;
            public void Dispose() {
                Release(ref Staging);Release(ref RTV);Release(ref SRV);Release(ref Resource);Release(ref Chain);
            }
        }
        public Texture Data(int w,int h,Array bytes,bool floating=false,bool mips=false,bool bgra=false) {
            int pitch=w*(floating?16:4);
            if(Buffer.ByteLength(bytes)!=h*pitch)throw new ArgumentException("texture data size");
            var d=new TextureDesc{Width=(uint)w,Height=(uint)h,ArraySize=1,Mips=mips?0u:1u,
                Format=floating?2:(bgra?BGRA:RGBA),Samples=1,Bind=mips?40u:8u,Misc=mips?1u:0u};
            var t=new Texture{W=w,H=h};
            var pin=GCHandle.Alloc(bytes,GCHandleType.Pinned);
            try {
                var src=new InitData{Data=pin.AddrOfPinnedObject(),Pitch=(uint)pitch};
                t.Resource=Texture2D(d,mips?null:&src);
                t.SRV=View(t.Resource,7);
                if(mips){Update(t.Resource,src.Data,(uint)pitch);Mips(t);}
                return t;
            }catch{t.Dispose();throw;}finally{pin.Free();}
        }
        public void UpdateField(Texture t,byte[] data) {
            if(data.Length!=t.W*t.H*4)throw new ArgumentException("field size");
            fixed(byte* ptr=data)Update(t.Resource,(IntPtr)ptr,(uint)t.W*4);
        }
        void Update(IntPtr resource,IntPtr ptr,uint stride) {
            var fn=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,uint,IntPtr,IntPtr,uint,uint,void>)Fn(context,48);
            fn(context,resource,0,IntPtr.Zero,ptr,stride,0);
        }
        public void Mips(Texture texture) =>
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,void>)Fn(context,54))(context,texture.SRV);
        public Texture Target(int w,int h,IntPtr window,bool asTexture=false) {
            var t=new Texture{W=w,H=h};
            try {
                if(window==IntPtr.Zero) {
                    var td=new TextureDesc{Width=(uint)w,Height=(uint)h,Mips=asTexture?0u:1u,
                        ArraySize=1,Format=BGRA,Samples=1,Bind=asTexture?40u:32u,Misc=asTexture?1u:0u};
                    t.Resource=Texture2D(td,null);
                    if(asTexture)t.SRV=View(t.Resource,7);
                }else{
                    var sd=new SwapDesc{Width=(uint)w,Height=(uint)h,Denom=1,Format=BGRA,Samples=1,Usage=32,Buffers=1,Window=window,Windowed=1};
                    IntPtr chain=IntPtr.Zero;
                    Check(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,SwapDesc*,IntPtr*,int>)Fn(factory,10))(factory,device,&sd,&chain));
                    t.Chain=chain;
                    // Do not let DXGI take over Alt+Enter or window placement.
                    ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,uint,int>)Fn(factory,8))(factory,window,7);
                    Guid id=new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
                    IntPtr resource=IntPtr.Zero;
                    Check(((delegate* unmanaged[Stdcall]<IntPtr,uint,Guid*,IntPtr*,int>)Fn(chain,9))(chain,0,&id,&resource));
                    t.Resource=resource;
                }
                t.RTV=View(t.Resource,9);
                return t;
            }catch{t.Dispose();throw;}
        }
        public void Draw(Texture dest,string shader,float[] data,Texture noise,Texture field,Texture sky,Texture rays,Texture detail=null) {
            if(data.Length!=256)throw new ArgumentException("constant buffer length");
            fixed(float* ptr=data)Update(constants,(IntPtr)ptr,0);
            IntPtr rtv=dest.RTV;
            var om=(delegate* unmanaged[Stdcall]<IntPtr,uint,IntPtr*,IntPtr,void>)Fn(context,33);
            om(context,1,&rtv,IntPtr.Zero);
            Viewport vp=new Viewport{W=dest.W,H=dest.H,Max=1};
            ((delegate* unmanaged[Stdcall]<IntPtr,uint,Viewport*,void>)Fn(context,44))(context,1,&vp);
            var pixel=Shader(shader);
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,uint,void>)Fn(context,9))(context,pixel,IntPtr.Zero,0);
            var res=(delegate* unmanaged[Stdcall]<IntPtr,uint,uint,IntPtr*,void>)Fn(context,8);
            IntPtr* textures=stackalloc IntPtr[5]{noise?.SRV??IntPtr.Zero,field?.SRV??IntPtr.Zero,
                sky?.SRV??IntPtr.Zero,rays?.SRV??IntPtr.Zero,detail?.SRV??IntPtr.Zero};
            res(context,0,5,textures);
            ((delegate* unmanaged[Stdcall]<IntPtr,uint,uint,void>)Fn(context,13))(context,3,0);
            for(int i=0;i<5;i++)textures[i]=IntPtr.Zero;
            res(context,0,5,textures);
            om(context,0,null,IntPtr.Zero);
        }
        public bool Present(Texture dest,bool wait=false) {
            var present=(delegate* unmanaged[Stdcall]<IntPtr,uint,uint,int>)Fn(dest.Chain,8);
            int hr=present(dest.Chain,0,wait?0u:8u);
            if(hr==unchecked((int)0x887a000a))return false;
            if(hr==unchecked((int)0x887a0001) && !wait)hr=present(dest.Chain,0,0);
            Check(hr);return hr==0;
        }
        public Bitmap Snapshot(Texture src,Bitmap reuse=null) {
            int w=src.W,h=src.H;
            var d=new TextureDesc{Width=(uint)w,Height=(uint)h,ArraySize=1,Mips=1,Format=BGRA,Samples=1,Usage=3,Access=0x20000};
            if(src.Staging==IntPtr.Zero)src.Staging=Texture2D(d,null);
            IntPtr copy=src.Staging;
            {
                ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,void>)Fn(context,47))(context,copy,src.Resource);
                var map=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,uint,uint,uint,MapData*,int>)Fn(context,14);
                MapData m=new MapData();
                Check(map(context,copy,0,1,0,&m));
                try {
                    var result=reuse??new Bitmap(w,h,PixelFormat.Format32bppRgb);
                    var bits=result.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);
                    try {
                        for(int y=0;y<h;y++)Buffer.MemoryCopy((byte*)m.Data+y*m.Pitch,(byte*)bits.Scan0+y*bits.Stride,w*4,w*4);
                    }finally{result.UnlockBits(bits);}
                    return result;
                }finally{((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,uint,void>)Fn(context,15))(context,copy,0);}
            }
        }
        public void Dispose() {
            DropMesh();
            foreach(var pair in shaders){var p=pair.Value;Release(ref p);}
            shaders.Clear();
            Release(ref wrap); Release(ref clamp); Release(ref constants); Release(ref vertex);
            Release(ref factory); Release(ref context); Release(ref device);
        }
    }
}
