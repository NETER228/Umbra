using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Umbra
{
    // Geometry common to the two illustrated scenes. Work in a 1920 x 1080 safe
    // area, extending the drawing outwards for wider monitors.
    internal sealed partial class PanelArt
    {
        readonly Random rng=new Random(41231);
        Graphics g;
        float outside;
        float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
        static Color C(int rgb,int alpha=255)=>Theme.ColorOf(rgb,alpha);
        static PointF P(float x,float y)=>new PointF(x,y);
        static PointF Polar(float x,float y,float a,float radius)=>P(x+radius*(float)Math.Cos(a),y+radius*(float)Math.Sin(a));
        const float Tau=(float)Math.PI*2;
        public static GraphicsDevice.Texture Create(GraphicsDevice gpu,int width,string name){
            const int height=1296;
            var panel=new PanelArt();
            using(var paper=new Bitmap(width,height,PixelFormat.Format32bppArgb)){
                using(panel.g=Graphics.FromImage(paper)){
                    var pen=panel.g;
                    pen.SmoothingMode=SmoothingMode.AntiAlias;pen.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    pen.TranslateTransform((width-2304)*.5f,0);pen.ScaleTransform(1.2f,1.2f);
                    panel.outside=(width-2304)/2.4f;
                    if(name=="Vesper")panel.Cathedral();else panel.Room(name=="Loft.P");
                }
                var bits=paper.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                var pixels=new byte[width*height*4];
                try{Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);}finally{paper.UnlockBits(bits);}
                return gpu.Data(width,height,pixels,false,true,true);
            }
        }
        void Box(int c,float x,float y,float w,float h,int alpha=255){
            using(var b=new SolidBrush(C(c,alpha)))g.FillRectangle(b,x,y,w,h);
        }
        void Fade(int a,int b,float x,float y,float w,float h,bool horizontal=false,int aa=255,int ba=255){
            using(var brush=new LinearGradientBrush(new RectangleF(x-.5f,y-.5f,w+1,h+1),C(a,aa),C(b,ba),horizontal?0:90))
                g.FillRectangle(brush,x,y,w,h);
        }
        void Oval(int c,float x,float y,float rx,float ry,int alpha=255){
            using(var b=new SolidBrush(C(c,alpha)))g.FillEllipse(b,x-rx,y-ry,rx*2,ry*2);
        }
        void Rim(int c,float w,float x,float y,float r,int alpha=255){
            using(var pen=new Pen(C(c,alpha),w))g.DrawEllipse(pen,x-r,y-r,r*2,r*2);
        }
        void Line(int c,float w,float x1,float y1,float x2,float y2,int alpha=255){
            using(var p=new Pen(C(c,alpha),w){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(p,x1,y1,x2,y2);
        }
        void Poly(int c,params PointF[] points){
            using(var b=new SolidBrush(C(c)))g.FillPolygon(b,points);
        }
        void Glow(int c,int alpha,float x,float y,float rx,float ry){
            using(var path=new GraphicsPath()){
                path.AddEllipse(x-rx,y-ry,2*rx,2*ry);
                using(var brush=new PathGradientBrush(path)){
                    brush.CenterColor=C(c,alpha);brush.SurroundColors=new[]{C(c,0)};
                    brush.SetSigmaBellShape(1,1);g.FillPath(brush,path);
                }
            }
        }
        void Curve(int c,float thickness,PointF a,PointF b,PointF d,PointF e,int alpha=255){
            using(var p=new Pen(C(c,alpha),thickness){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawBezier(p,a,b,d,e);
        }
        void Round(int c,float x,float y,float w,float h,float r,int alpha=255){
            using(var path=Theme.Round(new RectangleF(x,y,w,h),r))
            using(var brush=new SolidBrush(C(c,alpha)))g.FillPath(brush,path);
        }
    }
}
