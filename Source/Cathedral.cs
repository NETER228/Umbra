using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Umbra
{
    internal sealed partial class PanelArt
    {
        const int Iron=0x100b16,Ash=0x38212a,Lead=0x1e0a12,Gold=0xffaf55;
        static readonly int[] rubies={0x8c0929,0xc11129,0xf42235,0xd7162e,0xab0a20,0xff4841,0x861130,0xff6a46,0xffbd66};
        int Jewel()=>rubies[rng.Next(rubies.Length)];
        void Arch(float x,float y,float half,float end,int fill,int frame,float pen){
            using(var path=Pointed(x,y,half,end)){
                if(fill>=0)using(var b=new SolidBrush(C(fill)))g.FillPath(b,path);
                if(pen>0)using(var edge=new Pen(C(frame),pen))g.DrawPath(edge,path);
            }
        }
        GraphicsPath Pointed(float x,float y,float r,float end){
            var p=new GraphicsPath();
            p.AddLine(x-r,end,x-r,y+2.02f*r);
            p.AddBezier(x-r,y+2.02f*r,x-r,y+1.01f*r,x-r*.61f,y+.47f*r,x,y);
            p.AddBezier(x,y,x+r*.61f,y+.47f*r,x+r,y+1.01f*r,x+r,y+2.02f*r);
            p.AddLine(x+r,y+2.02f*r,x+r,end);p.CloseFigure();return p;
        }
        void Rosette(float x,float y,float r,int count,bool grand){
            var transform=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(r/200,r/200);
            Oval(0x621022,0,0,202,202);
            for(int j=0;j<count;j++){
                float half=Tau/count*.5f;
                for(int l=0;l<10;l++){
                    float a=19*l+8,b=a+19;
                    Poly(Jewel(),Polar(0,0,-half,a),P(a,0),P(b,0),Polar(0,0,-half,b));
                    Poly(Jewel(),P(a,0),Polar(0,0,half,a),Polar(0,0,half,b),P(b,0));
                }
                g.RotateTransform(360f/count);
            }
            Rim(Iron,12,0,0,203);Rim(0x643037,2,0,0,210);Rim(Gold,2,0,0,194);
            for(int j=0;j<count;j++){
                float w=grand?25:38;
                using(var path=new GraphicsPath()){
                    path.AddBezier(26,0,65,-.54f*w,99,-w,124,-w);
                    path.AddBezier(124,-w,161,-w,169,-4,177,0);
                    path.AddBezier(177,0,169,4,161,w,124,w);
                    path.AddBezier(124,w,99,w,65,.54f*w,26,0);
                    using(var bar=new Pen(C(Lead),6))g.DrawPath(bar,path);
                    using(var fine=new Pen(C(0xfeae66),1.2f))g.DrawPath(fine,path);
                }
                Line(Lead,3,27,0,105,0);
                for(int i=0;i<2;i++){
                    int side=i*2-1;
                    Curve(Lead,2.4f,P(75,0),P(100,0),P(118,side*27),P(141,side*20));
                    Poly(0xffcd6b,P(77,0),P(91,side*9),P(108,0),P(91,side*2));
                    Oval(0xff6b2e,126,side*11,7,7);
                    Rim(Lead,2,126,side*11,7);
                }
                Oval(0x9b0827,134,0,15,15);Rim(Lead,3,134,0,15);
                Poly(0xffc77c,P(120,0),P(135,-12),P(149,0),P(135,12));
                Oval(0xff2638,134,0,6,6);
                if(grand){
                    Oval(0xf3683a,182,0,8,8);Rim(Lead,3,182,0,9);
                    Oval(0xffd185,182,0,4,4);
                }
                g.RotateTransform(180f/count);
                Line(Iron,4.7f,25,0,157,0);
                Oval(0x941635,163,0,16,16);Rim(Iron,3.8f,163,0,16);
                for(int i=0;i<5;i++){
                    var a=Polar(163,0,i*Tau/5,8);
                    Oval(i==1?0xff963b:0xfe4c34,a.X,a.Y,5,5);
                }
                Oval(0xffcf61,163,0,3.8f,3.8f);
                g.RotateTransform(180f/count);
            }
            foreach(int radius in new[]{47,54,190,199})Rim(Lead,radius<100?4:2.4f,0,0,radius);
            for(int j=0;j<count*4;j++){
                var a=Polar(0,0,Tau*j/count*.25f,185);
                Oval(0xffdc83,a.X,a.Y,1.8f,1.8f);
            }
            Oval(0x3f1122,0,0,42,42);Rim(Gold,2,0,0,39);
            for(int j=0;j<10;j++){
                Oval(0xff442c,21,0,14,6);Oval(0xffc861,23,0,6,2.7f);
                g.RotateTransform(36);
            }
            Oval(0xffdb9c,0,0,11,11);Rim(Lead,2.5f,0,0,11);
            g.Restore(transform);
        }
        void Window(float x,float y,float w,float end){
            Arch(x,y-24,w+19,end+15,Iron,Ash,8);
            Arch(x,y-13,w+10,end+8,Lead,0x764541,2);
            Arch(x,y,w,end,0x65162d,Gold,3);
            var saved=g.Save();
            using(var clip=Pointed(x,y,w,end))g.SetClip(clip,CombineMode.Intersect);
            float step=w*.31f;
            for(int i=-4;i<=4;i++)for(float a=y;a<end+step;a+=step*2.7f){
                float xx=x+i*step,yy=a+(i%2==0?0:1.35f*step);
                var pts=new[]{P(xx,yy-step*1.35f),P(xx+step,yy),P(xx,yy+step*1.35f),P(xx-step,yy)};
                Poly(Jewel(),pts);
                using(var pen=new Pen(C(Lead),1.9f))g.DrawPolygon(pen,pts);
                if(i%2==0)Oval(0xffb055,xx,yy,2.6f,4);
            }
            int bars=w>58?3:2;
            for(int j=0;j<bars;j++){
                float u=2*w/bars;
                float xx=x-w+(j+.5f)*u;
                Arch(xx,y+w*2.29f,u*.46f,end,-1,Iron,6);
                Arch(xx,y+w*2.29f+12,u*.41f,end,-1,Gold,1.5f);
                for(float a=y+3.46f*w;a<end-13;a+=u*1.5f){
                    float size=u*.319f;
                    Oval(0xb1071a,xx,a,size,size);
                    Rim(Lead,3,xx,a,size);
                    Rim(0xffac51,1.5f,xx,a,size*.88f);
                    for(int i=0;i<6;i++){
                        var pt=Polar(xx,a,i*Tau/6,size*.52f);
                        Oval(0xff5d2f,pt.X,pt.Y,size*.26f,size*.26f);
                    }
                    Oval(0xffce65,xx,a,size*.22f,size*.22f);
                }
            }
            for(float a=y+2.1f*w;a<end;a+=w*.69f)Line(Lead,3,x-w,a,x+w,a);
            Rosette(x,y+1.62f*w,w*.693f,9,false);
            g.Restore(saved);
        }
        void Pillar(float x,float w,float foot){
            Box(0x08070c,x-w,-30,2*w,foot+31);
            for(int i=0;i<5;i++){
                float left=x-w+i*.4f*w;
                Fade(0x0b0810,0x48212a,left,-17,w*.38f,foot+18,true);
                Fade(0x28121a,0x0c090f,left+w*.14f,-17,w*.25f,foot+18,true);
                Box(0x7d382e,left+w*.094f,0,1.2f,foot,127);
                for(int j=0;j<12;j++)Box(0x09070a,left,j*73+i%2*37,.398f*w,1);
            }
            foreach(float y in new[]{foot-29,foot-71,388,401}){
                Box(0x120910,x-w*1.12f,y,2.24f*w,17);
                Box(Ash,x-w*1.12f,y+2,2.24f*w,2);
                Box(0x623235,x-w*1.12f,y+11,2.24f*w,2);
            }
            Fade(0x31171d,0x0e0a12,x-w*1.25f,foot-47,2.5f*w,47);
            Box(0x67342f,x-w*1.3f,foot-44,2.6f*w,3);
        }
        void Cathedral(){
            g.Clear(C(0x0c0810));
            for(int i=-4;i<=4;i++){
                if(i==0)continue;
                int side=Math.Sign(i);
                float x=960+side*(539+(Math.Abs(i)-1)*372);
                if(x<-outside-270||x>1920+outside+270)continue;
                Fade(0x110b14,0x36111d,x-196,0,392,875);
                for(int j=0;j<4;j++)Arch(x,-123-j*19,157+j*16,859,-1,j%2==0?Ash:Iron,11);
                Window(x,Math.Abs(i)==1?88:-141,Math.Abs(i)==1?106:124,756);
                Glow(0xff371d,45,x,499,217,548);
                for(int j=-4;j<=4;j++)Arch(x+33*j,770,14,831,0x100a11,0x5e272a,2.3f);
                Pillar(x+side*184,63,879);
            }
            Fade(0x170c19,0x471321,603,-20,714,870);
            for(int i=0;i<8;i++)Arch(960,-203-i*18,282+i*13,840,-1,i%2==0?Iron:Ash,12);
            for(int i=0;i<3;i++)Window(960+(i-1)*162,i==1?561:511,61,799);
            for(int j=0;j<7;j++)Rim(j%2==0?0x693038:Iron,9,960,303,245+8*j);
            Rosette(960,303,239,16,true);
            foreach(int x in new[]{613,1307})Pillar(x,58,865);
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<5;i++)
                    Curve(i%2==0?Ash:Iron,9,P(960+side*(339+9*i),418),P(960+side*339,172),P(960+side*226,0),P(960+side*73,-116-13*i));
            }
            for(int j=0;j<5;j++){
                float w=330+j*27;
                Box(0x0b080e,960-w,803+j*10,2*w,10);
                Box(0x65262b,960-w,803+j*10,w*2,2);
            }
            for(int j=0;j<42;j++){
                float x=R(189,1731);
                if(Math.Abs(x-960)<193)continue;
                float y=R(762,809);
                Box(0x623023,x-1,y,3,827-y);Oval(0xffd574,x,y,1.58f,3.32f);
                Glow(0xff6018,135,x,y,10,14);
            }
        }
    }
}
