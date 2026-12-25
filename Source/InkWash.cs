using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Umbra
{
    // The ink landscape is drawn from deterministic strokes at runtime.
    internal sealed class InkWash
    {
        const int H=1188;
        int W;
        float Ratio=>W/2112f;
        readonly Random rng=new Random(18806);
        Graphics g;
        float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        static Color C(int rgb,int alpha=255)=>Color.FromArgb(alpha,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
        static PointF P(float x,float y)=>new PointF(x,y);
        static double G(double x)=>Math.Exp(-x*x);
        public static GraphicsDevice.Texture Create(GraphicsDevice gpu,int width) {
            int W=width;
            var art=new InkWash{W=width};
            using(var paper=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
                using(art.g=Graphics.FromImage(paper))art.Draw();
                var bits=paper.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                var pixels=new byte[W*H*4];
                try{Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);}finally{paper.UnlockBits(bits);}
                return gpu.Data(W,H,pixels,false,true,true);
            }
        }
        void Draw() {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var wash=new LinearGradientBrush(P(0,0),P(0,H),C(0xe4ddca),C(0xfff8ec)))
                g.FillRectangle(wash,0,0,W,H);
            using(var sun=new LinearGradientBrush(P(977,223),P(977,560),C(0xb62b30),C(0xf26550)))
                g.FillEllipse(sun,W*.484f-157,225,314,314);
            using(var mist=new SolidBrush(C(0xfffff8,57))) {
                for(int s=0;s<46;s++){
                    float y=R(342,600);
                    g.FillEllipse(mist,R(313,1458)*Ratio,y,R(54,509)*Ratio,R(1,9));
                }
            }
            // Successive mountain ranges fade into a band of mist.
            Ridge(0,0xb6b8ae,280);
            Ridge(1,0x939d98,259);
            Ridge(2,0x637676,248);
            Ridge(3,0x3c5054,276);
            Ridge(4,0x1e2b30,331);
            Ridge(5,0x111921,301);
            g.TranslateTransform(W-2112,0);
            using(var branch=new Pen(C(0x201e24),17))g.DrawBezier(branch,P(1700,179),P(1775,238),P(1898,159),P(2100,61));
            Sakura(P(2153,233),3.29f,256,31,7);
            Sakura(P(1970,115),2.52f,158,17,6);
            Sakura(P(1849,219),3.87f,126,14,5);
            Sakura(P(1699,181),2.55f,117,13,5);
            Sakura(P(1880,222),1.99f,156,15,5);
        }
        void Ridge(int id,int color,int fade) {
            var heights=new float[W+1];
            int interval=256;
            while(interval>=2) {
                float amp=(float)Math.Pow(interval,.83f)*.49f;
                float a=R(-amp,amp),b=R(-amp,amp);
                for(int x=0;x<=W;x++) {
                    if(x>0 && x%interval==0){a=b;b=R(-amp,amp);}
                    heights[x]+=a+(b-a)*((x%interval)/(float)interval);
                }
                interval/=2;
            }
            float min=H;
            for(int x=0;x<=W;x++) {
                double y;
                double sx=x/Ratio;
                switch(id) {
                    case 0:y=532-162*G((sx-478)/223.0)-161*G((sx-1547)/174.0)-85*G((sx-1172)/120.0);break;
                    case 1:y=632-121*G((sx-354)/268.0)-197*G((sx-1419)/201.0)-146*G((sx-702)/153.0);break;
                    case 2:y=695-167*G((sx-389)/294.0)-114*G((sx-1580)/259.0);break;
                    case 3:y=819-181*G((sx-594)/188.0)-153*G((sx-280)/230.0)-54*G((sx-1625)/337.0);break;
                    case 4:y=939-157*G((sx-1686)/266.0)-96*G((sx-1965)/172.0)-49*G((sx-154)/246.0);break;
                    default:y=1136-276*G((sx-146)/446.0)-165*G((sx-1925)/372.0);break;
                }
                float f=(float)y+heights[x]*(id==3?.56f:.84f);
                if(id==3)f=(float)(f+(643-f)*.94*G((sx-609)/105.0));
                heights[x]=f;min=Math.Min(f,min);
            }
            var pts=new PointF[W+3];
            for(int i=0;i<=W;i++)pts[i]=P(i,heights[i]);pts[W+1]=P(W,H);pts[W+2]=P(0,H);
            var dark=C(color);
            using(var wash=new LinearGradientBrush(P(0,min-41),P(0,H+3),dark,id==5?dark:C(0xece9dc))) {
                float at=Math.Min(.978f,(fade+41)/(H+44-min));
                if(id!=5)wash.InterpolationColors=new ColorBlend(3) { Colors=new[]{dark,C(0xe8e7dd),C(0xe8e7dd)},Positions=new[]{0f,at,1f} };
                g.FillPolygon(wash,pts);
            }
            using(var brush=new SolidBrush(C(color,18))) {
                for(int x=4;x<W-8;x+=rng.Next(3,15)) {
                    float y=heights[x]+R(1,49);
                    float dx=R(-35,11);
                    g.FillPolygon(brush,new[]{P(x,y),P(x+R(3,12),y),P(x+dx,y+R(28,114))});
                }
            }
            int temple=(int)(607*Ratio);
            if(id==3)Pagoda(temple,heights[temple]+3);
            if(id>=2)using(var ink=new SolidBrush(C(color,233))) {
                for(int x=4;x<W;x+=rng.Next(3,11)){
                    float h=R(7,19)*(id-1)*(.35f+.62f*(float)Math.Abs(Math.Sin(x*.038)));
                    if(id==3&&Math.Abs(x-temple)<60)h*=.27f;
                    Pine(x,heights[x]+4,h,ink);
                }
                if(id==5) {
                    for(int i=0;i<27;i++) {
                        int x=(int)(rng.Next(110,519)*Ratio);
                        Pine(x,heights[x]+7,R(66,209),ink);
                    }
                }
            }
        }
        void Pine(float x,float y,float h,Brush ink) {
            var a=new PointF[31];
            a[0]=P(x,y-h);
            for(int i=1;i<16;i++){
                float u=i/16f;
                float w=h*(float)Math.Pow(u,.76)*(i%2==0?.054f:.139f);
                a[i]=P(x-w*R(.7f,1.3f),y-h+u*h+(i%2==0?-h*.081f:0));
                a[31-i]=P(x+w*R(.6f,1.26f),y-h+u*h+(i%2==0?-h*.081f:0));
            }
            g.FillPolygon(ink,a);
        }
        void Pagoda(float x,float y){
            using(var ink=new SolidBrush(C(0x26373c)))
            using(var gold=new SolidBrush(C(0xffd29b)))
            using(var pen=new Pen(C(0x293b40),2)) {
                g.FillRectangle(ink,x-67,y-9,134,13);
                for(int level=0;level<5;level++){
                    float w=81-7*level;
                    float b=y-6-level*32;
                    g.FillRectangle(ink,x-w*.45f,b-26,w*.90f,28);
                    for(int i=-3;i<=3;i++)g.FillRectangle(gold,x+i*w*.117f-1,b-12,R(2,4),8);
                    using(var roof=new GraphicsPath()){
                        roof.AddBezier(P(x-w,b-34),P(x-w*.86f,b-17),P(x-w*.49f,b-36),P(x,b-46));
                        roof.AddBezier(P(x,b-46),P(x+w*.49f,b-36),P(x+w*.86f,b-17),P(x+w,b-34));
                        roof.AddLine(P(x+w,b-34),P(x+w*.84f,b-21));
                        roof.AddLine(P(x+w*.84f,b-21),P(x,b-18));
                        roof.AddLine(P(x,b-18),P(x-w*.84f,b-21));
                        roof.CloseFigure();g.FillPath(ink,roof);
                    }
                    g.DrawLine(pen,x-w*.63f,b-6,x+w*.63f,b-6);
                    g.DrawLine(pen,x-w*.63f,b-1,x+w*.63f,b-1);
                }
                g.DrawLine(pen,x,y-171,x,y-220);
                for(int i=0;i<7;i++)g.FillEllipse(ink,x-6+i*.54f,y-178-i*5,12-i*1.08f,3);
            }
        }
        void Sakura(PointF start,float angle,float len,float thick,int depth) {
            float a=angle+R(-.26f,.26f);
            var end=P(start.X+(float)Math.Cos(a)*len,start.Y+(float)Math.Sin(a)*len);
            var mid=P((start.X+end.X)/2+R(-.16f,.16f)*len,(start.Y+end.Y)/2+R(-.16f,.16f)*len);
            using(var brush=new Pen(C(0x201e24,230),Math.Max(.9f,thick))){
                brush.StartCap=LineCap.Round;brush.EndCap=LineCap.Round;
                g.DrawLines(brush,new[]{start,mid,end});
            }
            if(depth>0){
                Sakura(end,a+R(-.28f,.22f),len*R(.68f,.89f),thick*.69f,depth-1);
                Sakura(end,a+(rng.Next(2)==0?-1:1)*R(.41f,1.12f),len*R(.5f,.77f),thick*.56f,depth-1);
            }
            if(depth<3 && rng.Next(4)>0){
                using(var flower=new SolidBrush(C(rng.Next(3)==0?0xaf2433:0xeb6f78,rng.Next(125,244)))){
                    for(int j=0;j<rng.Next(4,12);j++){
                        float x=end.X+R(-26,26),y=end.Y+R(-21,21),r=R(2,8);
                        g.FillEllipse(flower,x,y,r*1.3f,r);
                        if(j%3==0)g.FillEllipse(flower,x+r*.6f,y-r*.37f,r,r);
                    }
                }
            }
        }
    }
}
