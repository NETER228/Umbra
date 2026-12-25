using System;
using System.Drawing;
using System.Windows.Forms;
using static Umbra.Theme;

namespace Umbra
{
    internal sealed partial class Gallery
    {
        public bool CameraVisible=>!localPage&&cameraPanel&&cfg.Current==0&&!Settings&&!FriendsPage;
        bool cameraPanel;
        string dragParam;
        Point dragStart;
        int originalX,originalY;
        const float barX=678,barW=390;
        void OpenCamera(bool on) {
            cameraPanel=on;effectPanel=false;ClearHover();
            if(on)PreviewPaused=false;
            engine.Refresh();Invalidate();
        }
        void UpdateCamera() {
            colors[0]=-1;LoadPreview(0);
            studio.Changed();Invalidate();
        }
        static int Within(double n,int min,int max)=>(int)Math.Min(max,Math.Max(min,Math.Round(n)));
        bool StartDrag(Point pt,Hit hit) {
            if(!CameraVisible)return false;
            if(hit==null&&PreviewRect.Contains(pt)) {
                dragParam="centre";dragStart=pt;originalX=cfg.OffsetX;originalY=cfg.OffsetY;
            }
            else if(hit!=null&&hit.Key.StartsWith("bar."))dragParam=hit.Key;
            else return false;
            Capture=true;keyboard=false;focus=hit?.Key??"";Drag(pt);return true;
        }
        void Drag(Point pt){
            double t=Math.Max(0,Math.Min(1,(pt.X/Zoom-barX)/barW));
            switch(dragParam) {
                case "centre":
                    cfg.OffsetX=Within(originalX+1000.0*(pt.X-dragStart.X)/PreviewRect.Width,-320,320);
                    cfg.OffsetY=Within(originalY-1000.0*(pt.Y-dragStart.Y)/PreviewRect.Height,-180,180);
                    Cursor=Cursors.SizeAll;break;
                case "bar.zoom":cfg.Diameter=Within(70+55*t,70,125);break;
                case "bar.roll":cfg.Roll=Within(-35+70*t,-35,35);break;
                case "bar.pitch":cfg.Opening=Within(2+12*t,2,14);break;
            }
            engine.Dirty=true;
            Invalidate();
        }
        void FinishDrag(){
            if(dragParam==null)return;
            dragParam=null;Capture=false;Cursor=Cursors.Default;
            studio.Guard(UpdateCamera);
        }
        void StepValue(string key,int dir) {
            if(key=="bar.zoom")cfg.Diameter=Within(cfg.Diameter+dir,70,125);
            if(key=="bar.roll")cfg.Roll=Within(cfg.Roll+dir,-35,35);
            if(key=="bar.pitch")cfg.Opening=Within(cfg.Opening+dir,2,14);
            UpdateCamera();
        }
        void Camera(Canvas c){
            const int x=674;
            c.Symbol("tune",x+10,100,21,Accent);
            c.Label("ЧЁРНАЯ ДЫРА",new RectangleF(x+31,86,310,26),12,Accent,2);
            c.Label("Положение и размер",new RectangleF(x,113,399,39),26,Theme.Text,2);
            c.Label("Перетащите чёрную дыру мышью на предпросмотре.",new RectangleF(x,154,398,28),14,Sub);
            Bar(c,"bar.zoom",190,"Размер",cfg.Diameter,70,125," %");
            Bar(c,"bar.roll",247,"Поворот",cfg.Roll,-35,35,"°");
            Bar(c,"bar.pitch",304,"Наклон диска",cfg.Opening,2,14,"°");
            var restore=new RectangleF(x,375,161,51);
            var done=new RectangleF(x+174,375,224,51);
            c.Box(restore,Hot("resetCamera")?0x35373f:Soft,13);
            c.Symbol("reset",x+30,400,19,Sub);
            c.Label("Сбросить",new RectangleF(x+29,375,126,50),15,Theme.Text,1,1);
            c.Box(done,Hot("doneCamera")?0xffab7a:Accent,13);
            c.Label("Готово",done,16,Dark,2,1);
            Target("resetCamera",restore,()=>{cfg.ResetHorizon();UpdateCamera();});
            Target("doneCamera",done,()=>OpenCamera(false));
        }
        void Bar(Canvas c,string id,int top,string label,int value,int min,int max,string suffix) {
            float u=(value-min)/(float)(max-min);
            float x=barX+barW*u;
            c.Label(label,new RectangleF(674,top,280,24),15,Theme.Text,1);
            c.Label(value+suffix,new RectangleF(973,top,99,24),14,Sub,1,2);
            float y=top+36;
            c.Edge(barX,y,barX+barW,y,0x353640,5);
            if(u>0)c.Edge(barX,y,x,y,Accent,5);
            if(Hot(id)||dragParam==id)c.Dot(x,y,13,Accent,53);
            c.Dot(x,y,7.5f,Accent);
            c.Dot(x,y,3.8f,0xffddc7);
            Target(id,new RectangleF(barX-7,y-14,barW+14,28),()=>StepValue(id,1),"Перетащите бегунок или нажимайте стрелки");
        }
    }
}
