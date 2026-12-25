using System;
using System.Drawing;

namespace Umbra
{
    internal sealed partial class Motion
    {
        public readonly float[] Values=new float[256];
        public double Clock;
        double lastWake=-1;
        float lastX,lastY;
        bool entered;
        int nextWake;
        double pondTime;
        readonly Carp[] koi=new Carp[7];
        float ratio;
        public Motion(float aspect,float time=0) {
            Clock=time;
            Reset(aspect);
            Values[9]=1;
            Values[2]=time; Values[3]=aspect;
            Fish(0,null);
            SetBubbles(time);
        }
        struct Carp {public double x,y,a,speed,size,phase,bend;public int style;}
        void Reset(float aspect) {
            ratio=aspect;
            Set(0,-.17,.071,.32,.298,0);
            Set(1,.122,.023,-.63,.32,1);
            Set(2,.31,-.144,-2.085,.246,2);
            Set(3,.042,-.277,2.966,.206,4);
            Set(4,-.31,-.19,1.97,.245,3);
            Set(5,.25,.3,.294,.184,0);
            Set(6,-.057,.325,-2.93,.185,1);
        }
        void Set(int i,double x,double y,double angle,double length,int kind) {
            koi[i]=new Carp{x=x*ratio,y=y,a=angle,speed=.044+.001*i,size=length*Math.Min(1,ratio/.93),
                phase=i*2.355,style=kind};
        }
        static double Clip(double v,double limit)=>Math.Max(-limit,Math.Min(limit,v));
        static float Blend(float a,float b,double h)=>(float)(a+(b-a)*h);
        public void Advance(string name,double dt,double time,float aspect,PointF? cursor,IconField field,float speed=1) {
            if(Math.Abs(aspect-ratio)>.026)Reset(aspect);
            Clock=time;
            var v=Values;
            v[2]=(float)time;v[3]=aspect;v[15]=(float)dt;
            v[7]*=(float)Math.Exp(-dt*5);
            v[6]=Blend(v[6],cursor.HasValue?1:0,1-Math.Exp(-dt*6.4));
            for(int i=0;i<8;i++){
                v[18+i*4]+=(float)dt;
                if(v[18+i*4]>1.85)v[19+i*4]=Math.Max(0,v[19+i*4]-(float)dt*2);
            }
            if(cursor.HasValue) {
                float x=cursor.Value.X,y=cursor.Value.Y;
                if(!entered){v[4]=lastX=x;v[5]=lastY=y;}
                double k=1-Math.Exp(-dt*10.8);
                v[4]=Blend(v[4],x,k);v[5]=Blend(v[5],y,k);
                float dx=x-lastX,dy=y-lastY;
                double travel=Math.Sqrt(dx*dx+dy*dy);
                v[7]=Math.Max(v[7],(float)Math.Min(1.0,travel*17));
                if((travel>.012 && time-lastWake>.082) || !entered || (time-lastWake>1.92 && name=="Koi")) {
                    int off=16+nextWake*4;
                    v[off]=x;v[off+1]=y;v[off+2]=0;
                    v[off+3]=.44f+.55f*v[7];
                    v[12]=(float)(dx/Math.Max(.052,travel));v[13]=(float)(dy/Math.Max(.052,travel));
                    nextWake=(nextWake+1)%8; lastWake=time; lastX=x;lastY=y;
                }
            }
            entered=cursor.HasValue;
            if(name=="Aero")FloatBubbles(dt*speed,time,cursor,field);
            if(name=="Outrun")
                v[208]+=(float)(dt*speed*(cursor?.Y??0)*.465);
            if(name=="Koi") {
                double remaining=Math.Min(.21,dt*speed);
                do {
                    double step=Math.Min(1.0/32.0,remaining);
                    Fish(step,field);
                    remaining-=step;
                }while(remaining>.00001);
            }
        }
        void Fish(double dt,IconField field) {
            var v=Values;
            pondTime+=dt;
            for(int i=0;i<koi.Length;i++){
                var a=koi[i];
                double dx=Math.Cos(a.a),dy=Math.Sin(a.a);
                double x=a.x+dx*a.size*.42,y=a.y+dy*a.size*.42;
                double ax=dx*1.1-.48*y,ay=dy*1.1+.44*a.x;
                double wobble=Math.Sin(pondTime*1.39+i*5.2)*.23+Math.Sin(pondTime*.52+i*12.49)*.31;
                ax-=dy*wobble;ay+=dx*wobble;
                double close=v[6];
                if(close>.004){
                    double mx=v[4]-x,my=v[5]-y;
                    double d=Math.Sqrt(mx*mx+my*my)+.001;
                    close*=Math.Max(.26,1-d*.64);
                    double turn=close*3.0*Clip((d-.059)*13,1.0);
                    ax+=mx/d*turn;ay+=my/d*turn;
                }
                for(int j=0;j<koi.Length;j++)if(i!=j){
                    var b=koi[j];
                    double rx=x-b.x,ry=y-b.y;
                    double d=Math.Sqrt(rx*rx+ry*ry)+.0001;
                    double force=Math.Max(0,.176-d)*24.0/d;
                    ax+=rx*force;ay+=ry*force;
                }
                if(field!=null)foreach(PointF c in field.Centres) {
                    double rx=x-c.X,ry=y-c.Y;
                    double d2=rx*rx+ry*ry;
                    if(d2>.033)continue;
                    double r=Math.Sqrt(d2)+.0001;
                    double force=Math.Max(0,.086+field.Radius*.5-r)*41.0/r;
                    ax+=rx*force;ay+=ry*force;
                }
                ax-=Math.Sign(x)*Math.Max(0,Math.Abs(x)-ratio*.5+.115)*36;
                ay-=Math.Sign(y)*Math.Max(0,Math.Abs(y)-.38)*36;
                double diff=Math.Atan2(dx*ay-dy*ax,dx*ax+dy*ay);
                double steer=Clip(diff*1.74,1.63);
                a.bend+=(steer-a.bend)*(1.0-Math.Exp(-dt*4.3));
                a.a+=a.bend*dt;
                double speed=.044+.017*Math.Sin(pondTime*1.14+i*1.23)+close*.071;
                a.speed+=(speed-a.speed)*(1-Math.Exp(-dt*2.6));
                a.x=Clip(a.x+dt*Math.Cos(a.a)*a.speed,ratio*.5-.029);
                a.y=Clip(a.y+dt*Math.Sin(a.a)*a.speed,.469);
                a.phase+=dt*(2.44+32*a.speed);
                koi[i]=a;
                int off=48+i*4;
                v[off]=(float)a.x;v[off+1]=(float)a.y;
                v[off+2]=(float)Math.Cos(a.a);v[off+3]=(float)Math.Sin(a.a);
                off+=64;
                v[off]=(float)a.size;v[off+1]=(float)a.phase;v[off+2]=a.style;v[off+3]=(float)a.bend;
            }
        }
    }
}
