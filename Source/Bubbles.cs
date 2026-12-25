using System;
using System.Drawing;

namespace Umbra
{
    internal sealed partial class Motion
    {
        struct Bubble {
            public float anchorX,anchorY,r,x,y,vx,vy;
            public Bubble(float x,float y,float radius){
                anchorX=x;anchorY=y;r=radius;this.x=this.y=vx=vy=0;
            }
        }
        readonly Bubble[] air={
            new Bubble(-.42f,.18f,.042f),new Bubble(-.30f,.04f,.058f),
            new Bubble(.08f,.341f,.036f),new Bubble(.38f,.202f,.046f),
            new Bubble(.204f,-.353f,.069f),new Bubble(.071f,-.15f,.037f),
            new Bubble(.398f,-.157f,.073f),new Bubble(-.318f,-.21f,.083f),
            new Bubble(.127f,.186f,.104f),new Bubble(-.235f,.318f,.093f),
            new Bubble(-.101f,.041f,.154f)
        };
        PointF Home(int i,double t){
            return new PointF(air[i].anchorX*ratio+.035f*(float)Math.Cos(t*.269+i*12),
                air[i].anchorY+.047f*(float)Math.Sin(t*(.41-i*.014)+i*4.7));
        }
        void SendAir(int i){
            int k=212+4*i;
            Values[k]=air[i].x;Values[k+1]=air[i].y;Values[k+2]=air[i].r;
            Values[k+3]=Math.Min(1,Math.Abs(air[i].vx)+Math.Abs(air[i].vy));
        }
        void SetBubbles(double time){
            for(int i=0;i<air.Length;i++){
                var home=Home(i,time);air[i].x=home.X;air[i].y=home.Y;SendAir(i);
            }
        }
        void FloatBubbles(double dt,double time,PointF? mouse,IconField field){
            float remaining=(float)Math.Min(.18,dt);
            while(remaining>0){
                float step=Math.Min(remaining,.019f);
                for(int i=0;i<air.Length;i++){
                    var b=air[i];var target=Home(i,time);
                    float ax=(target.X-b.x)*5.3f,ay=(target.Y-b.y)*5.3f;
                    void Push(float x,float y,float radius,float force){
                        float dx=b.x-x,dy=b.y-y,rr=dx*dx+dy*dy;
                        if(rr>=radius*radius)return;
                        if(rr<1e-8f){dx=.00012f;rr=dx*dx;}
                        float length=(float)Math.Sqrt(rr);
                        float weight=(radius-length)*force/length;
                        ax+=dx*weight;ay+=dy*weight;
                    }
                    if(mouse.HasValue)Push(mouse.Value.X,mouse.Value.Y,b.r+.067f,63);
                    if(field!=null)foreach(var p in field.Centres)Push(p.X,p.Y,b.r+field.Radius*.63f,28);
                    for(int j=0;j<air.Length;j++)if(i!=j)Push(air[j].x,air[j].y,(b.r+air[j].r)*.91f,13);
                    b.vx=(b.vx+step*ax)/(1+step*3.48f);
                    b.vy=(b.vy+step*ay)/(1+step*3.48f);
                    b.x=(float)Clip(b.x+step*b.vx,ratio*.5);
                    b.y=(float)Clip(b.y+step*b.vy,.48);
                    air[i]=b;SendAir(i);
                }
                remaining-=step;
            }
        }
    }
}
