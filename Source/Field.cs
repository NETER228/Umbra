using System;
using System.Drawing;
using GpuTexture=Umbra.GraphicsDevice.Texture;

namespace Umbra
{
    // A compact displacement field. Nearby icons contribute a smooth gradient,
    // a nearest-centre distance and a density mask, independent of file identity.
    internal sealed class IconField : IDisposable
    {
        public GpuTexture Map {get;private set;}
        public Rectangle Screen {get;private set;}
        public PointF[] Centres {get;private set;}=Array.Empty<PointF>();
        public float Radius {get;private set;}
        public int Count => Centres.Length;
        public readonly int Width,Height;
        readonly GraphicsDevice gpu;
        readonly byte[] pixels;
        readonly float[] sum;
        public IconField(GraphicsDevice gpu,Rectangle screen) {
            this.gpu=gpu;
            Screen=screen; Height=Math.Min(480,Math.Max(128,screen.Height/3));
            Width=Math.Max(64,(int)Math.Round((double)screen.Width*Height/screen.Height));
            pixels=new byte[Width*Height*4];
            sum=new float[pixels.Length];
        }
        public void Set(Point[] points,int iconSize) {
            var coords=new System.Collections.Generic.List<PointF>();
            Array.Clear(sum,0,sum.Length);
            float asp=(float)Screen.Width/Screen.Height;
            Radius=Math.Max(.062f,Math.Min(.19f,(iconSize*1.72f+9)/Screen.Height));
            int r=(int)Math.Ceiling(Radius*Height);
            foreach(Point pt in points){
                if(!Screen.Contains(pt))continue;
                var c=new PointF((pt.X-Screen.Left)/(float)Screen.Height-asp*.5f,.5f-(pt.Y-Screen.Top)/(float)Screen.Height);
                coords.Add(c);
                float cx=(c.X/asp+.5f)*Width-.5f,cy=(.5f-c.Y)*Height-.5f;
                for(int y=Math.Max(0,(int)cy-r);y<=Math.Min(Height-1,(int)cy+r);y++){
                    float dy=(cy-y)/r;
                    for(int x=Math.Max(0,(int)cx-r);x<=Math.Min(Width-1,(int)cx+r);x++){
                        float dx=(x-cx)/r, d=dx*dx+dy*dy;
                        if(d>=1)continue;
                        int k=4*(y*Width+x);
                        float f=(1-d)*(1-d); f*=f;
                        sum[k]+=dx*f*3.6f; sum[k+1]+=dy*f*3.6f;
                        sum[k+2]=Math.Max(sum[k+2],1-(float)Math.Sqrt(d));
                        sum[k+3]+=f;
                    }
                }
            }
            Centres=coords.ToArray();
            for(int i=0;i<pixels.Length;i+=4){
                pixels[i]=Byte(128+sum[i]*127); pixels[i+1]=Byte(128+sum[i+1]*127);
                pixels[i+2]=Byte(sum[i+2]*255); pixels[i+3]=Byte(sum[i+3]*210);
            }
            if(Map==null) Map=gpu.Data(Width,Height,pixels);
            else gpu.UpdateField(Map,pixels);
        }
        static byte Byte(float f)=>(byte)Math.Min(255,Math.Max(0,f+.5f));
        public void Dispose(){Map?.Dispose();Map=null;}
    }
}
