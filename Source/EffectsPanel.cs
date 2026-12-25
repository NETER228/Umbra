using System;
using System.Drawing;
using System.Windows.Forms;
using static Umbra.Theme;

namespace Umbra
{
    internal sealed partial class Gallery
    {
        void SheetButton(Canvas c,float x,int by){
            var r=new RectangleF(x,453,34,34);
            string id=by>0?"nextSheet":"prevSheet";
            c.Box(r,Hot(id)?0x393a42:Soft,10);
            c.Symbol(by>0?"right":"left",x+17,470,18,Theme.Text);
            Target(id,r,()=>TurnSheet(by),by>0?"Следующая страница • PgDn":"Предыдущая страница • PgUp");
        }
        void SetEffects(bool show){
            cameraPanel=false;effectPanel=show;
            if(show)PreviewPaused=false;
            ClearHover();engine.Refresh();Invalidate();
        }
        void Effects(Canvas c){
            const int x=674;
            int index=cfg.Current;
            var look=cfg.Looks[index];
            c.Label("Эффекты",new RectangleF(x,79,240,40),25,Theme.Text,2);
            c.Label(look.Stack==0?"Можно сочетать":"Включено  "+look.Count,new RectangleF(807,84,151,35),14,Sub,1,2);
            var done=new RectangleF(972,85,100,34);
            c.Box(done,Hot("closeFx")?0xffaf7b:Accent,10);
            c.Label("Готово",done,14,Dark,2,1);Target("closeFx",done,()=>SetEffects(false));
            for(int i=0;i<Scene.Effects.Length;i++){
                int k=i;
                int col=i%2,row=i/2;
                string id="fx"+k;
                var r=new RectangleF(x+col*203,130+row*37,195,32);
                bool on=look.Has(k);
                c.Box(r,on?0x42302b:Hot(id)?0x30323c:Card,9);
                if(on)c.Stroke(r,0xaa6649,9,1);
                if(on)c.Symbol("check",r.X+16,r.Y+16,16,Accent);else c.Dot(r.X+16,r.Y+16,2.6f,0x696b74);
                c.Label(Scene.Effects[i],new RectangleF(r.X+30,r.Y,162,32),14,on?Accent:Theme.Text,1);
                Target(id,r,()=>{
                    look.Toggle(k);
                    PreviewPaused=false;studio.Changed();
                },k==3?"Включает реакцию на мышь":"");
            }
            if(look.Stack!=0){
                SelectRow(c,x,357,398,"Интенсивность","intensity",new[]{"Мягко","Обычно","Ярко"},
                    look.Strength-1,i=>{look.Strength=i+1;studio.Changed();});
            }else{
                c.Label("Эффекты сохраняются отдельно для каждой сцены. Повторный щелчок выключает выбранный эффект.",new RectangleF(x,367,398,59),14,Sub,0,0,true);
            }
        }
        Service demoKind=Service.Steam;
        void TrySignal(Contact c){
            var source=c?.Kind??demoKind;
            if(c==null)demoKind=demoKind==Service.Steam?Service.Discord:Service.Steam;
            if(FriendsPage)ChangePage(false);
            PreviewPaused=false;
            var name=studio.Friends.Private?"Друг":c?.Name??"NeTeR";
            engine.Sample.Put(new Cue(source,name,engine.Now,true));
            engine.Refresh();ClearHover();Invalidate();
        }
    }
}
