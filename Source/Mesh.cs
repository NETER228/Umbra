using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Umbra
{
    internal sealed unsafe partial class GraphicsDevice
    {
        // Indexed instancing lets the vertex shader produce a different continuous
        // pleated sheet per instance. Only the triangle connectivity is stored on the CPU.
        const int Across=160, Along=32;
        IntPtr fabricVS,twoSided,indices;
        [StructLayout(LayoutKind.Sequential)] struct RasterDesc {
            public uint Fill,Culling,CCW;
            public int Bias;
            public float Clamp,Slope;
            public uint Clip,Scissor,Multisample,Lines;
        }
        sealed class MeshTarget:IDisposable {
            public Texture Color;
            public IntPtr Depth;
            public void Dispose(){Release(ref Depth);Color?.Dispose();}
        }
        readonly List<MeshTarget> cloth=new List<MeshTarget>();
        void InitMesh(){
            fabricVS=MakeShader("Fabric.vs",true);
            var rs=new RasterDesc{Fill=3,Culling=1,Clip=1};
            IntPtr raster=IntPtr.Zero,buf=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,RasterDesc*,IntPtr*,int>)Fn(device,22))(device,&rs,&raster));
            twoSided=raster;
            ushort[] order=new ushort[Across*Along*6];
            int i=0;
            for(int y=0;y<Along;y++)for(int x=0;x<Across;x++){
                int a=y*(Across+1)+x,b=a+1,c=a+Across+1,d=c+1;
                order[i++]=(ushort)a;order[i++]=(ushort)c;order[i++]=(ushort)b;
                order[i++]=(ushort)b;order[i++]=(ushort)c;order[i++]=(ushort)d;
            }
            fixed(ushort* ptr=order) {
                var layout=new BufferDesc{Bytes=(uint)order.Length*2,Bind=2,Usage=1};
                var init=new InitData{Data=(IntPtr)ptr};
                Check(((delegate* unmanaged[Stdcall]<IntPtr,BufferDesc*,InitData*,IntPtr*,int>)Fn(device,3))(device,&layout,&init,&buf));
            }
            indices=buf;
        }
        MeshTarget FabricTarget(int w,int h){
            int index=cloth.FindIndex(b=>b.Color.W==w&&b.Color.H==h);
            if(index>=0){
                var item=cloth[index];cloth.RemoveAt(index);cloth.Add(item);return item;
            }
            if(cloth.Count>=3){cloth[0].Dispose();cloth.RemoveAt(0);}
            var next=new MeshTarget();
            IntPtr tex=IntPtr.Zero;
            try{
                tex=Texture2D(new TextureDesc{Width=(uint)w,Height=(uint)h,Mips=1,ArraySize=1,Format=45,Samples=1,Bind=64},null);
                next.Depth=View(tex,10);
                next.Color=Target(w,h,IntPtr.Zero,true);
                cloth.Add(next);return next;
            }catch{next.Dispose();throw;}finally{Release(ref tex);}
        }
        public Texture Fabric(int w,int h,float[] values,int layers){
            if(indices==IntPtr.Zero)InitMesh();
            var target=FabricTarget(w,h);
            var pixel=Shader("Fabric.ps");
            values[204]=Across;values[205]=Along;
            fixed(float* ptr=values)Update(constants,(IntPtr)ptr,0);
            IntPtr rtv=target.Color.RTV,dsv=target.Depth,cb=constants;
            var bind=(delegate* unmanaged[Stdcall]<IntPtr,uint,IntPtr*,IntPtr,void>)Fn(context,33);
            bind(context,1,&rtv,dsv);
            float* clear=stackalloc float[4]{.69f,.86f,.96f,1};
            if(values[8]==1){clear[0]=.016f;clear[1]=.033f;clear[2]=.08f;}
            if(values[8]==2){clear[0]=.93f;clear[1]=.89f;clear[2]=.99f;}
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,float*,void>)Fn(context,50))(context,rtv,clear);
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,uint,float,byte,void>)Fn(context,53))(context,dsv,1,1,0);
            var set=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,uint,void>)Fn(context,11);
            var raster=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,void>)Fn(context,43);
            var index=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,uint,uint,void>)Fn(context,19);
            var viewport=new Viewport{W=w,H=h,Max=1};
            ((delegate* unmanaged[Stdcall]<IntPtr,uint,Viewport*,void>)Fn(context,44))(context,1,&viewport);
            ((delegate* unmanaged[Stdcall]<IntPtr,uint,uint,IntPtr*,void>)Fn(context,7))(context,0,1,&cb);
            set(context,fabricVS,IntPtr.Zero,0);
            raster(context,twoSided);
            index(context,indices,57,0);
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,uint,void>)Fn(context,9))(context,pixel,IntPtr.Zero,0);
            ((delegate* unmanaged[Stdcall]<IntPtr,uint,uint,uint,int,uint,void>)Fn(context,20))(context,Across*Along*6,(uint)layers,0,0,0);
            index(context,IntPtr.Zero,57,0);
            raster(context,IntPtr.Zero);
            set(context,vertex,IntPtr.Zero,0);
            bind(context,0,null,IntPtr.Zero);
            return target.Color;
        }
        public void TrimMesh(){
            foreach(var t in cloth)t.Dispose();
            cloth.Clear();
        }
        void DropMesh(){
            TrimMesh();
            Release(ref indices);Release(ref twoSided);Release(ref fabricVS);
        }
    }
}
