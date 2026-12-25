using System;
using System.Drawing;
using System.Windows.Forms;
using static Umbra.Theme;

namespace Umbra
{
    internal sealed partial class Gallery
    {
        void SettingsBody(Canvas c) {
            c.Label("Настройки",new RectangleF(32,87,525,55),33,Theme.Text,2);
            c.Label("Изменения применяются сразу и сохраняются на этом компьютере.",new RectangleF(34,143,975,27),15,Sub);
            var left=new RectangleF(32,192,509,476);
            var right=new RectangleF(563,192,509,476);
            c.Box(left,Card,17);c.Box(right,Card,17);
            c.Symbol("tune",70,234,24,Accent);
            c.Label("Изображение",new RectangleF(94,210,355,44),21,Theme.Text,1);
            c.Symbol("screen",602,234,23,Accent);
            c.Label("Рабочий стол",new RectangleF(626,210,355,44),21,Theme.Text,1);
            SelectRow(c,58,272,457,"Частота кадров","fps",new[]{"15","24","30","60"},cfg.Rate,
                i=>{cfg.Rate=i;studio.Changed();});
            SelectRow(c,58,362,457,"Разрешение отрисовки","scale",new[]{"50 %","75 %","100 %"},cfg.Quality,
                i=>{cfg.Quality=i;studio.Changed(true);});
            SelectRow(c,58,452,457,"Скорость движения","tempo",new[]{"0,5×","1×","1,5×"},cfg.Tempo,
                i=>{cfg.Tempo=i;studio.Changed();});
            SelectRow(c,58,542,457,"Яркость","bright",new[]{"55 %","70 %","85 %","100 %"},cfg.Brightness,
                i=>{cfg.Brightness=i;studio.Changed();});
            c.Label(engine.Painter.Gpu.Software?"Программная отрисовка ограничена 12 кадрами/с.":engine.Adapter,new RectangleF(58,622,452,29),13,Dim);
            SwitchRow(c,589,272,456,"Пауза под окнами","Остановить анимацию, если рабочий стол закрыт.", "cover",
                cfg.AutoPause,()=>{cfg.AutoPause=!cfg.AutoPause;studio.Changed();});
            SwitchRow(c,589,340,456,"Экономия заряда","Приостановить обои при работе от батареи.","battery",
                cfg.OnBattery,()=>{cfg.OnBattery=!cfg.OnBattery;studio.Changed();});
            SwitchRow(c,589,408,456,"Все мониторы","Показывать сцену на каждом экране.","screens",
                cfg.AllMonitors,()=>{cfg.AllMonitors=!cfg.AllMonitors;studio.Changed(true);});
            var startup=Options.AutoStart;
            SwitchRow(c,589,476,456,"Запускать с Windows","Открывать Umbra в трее после входа в систему.","login",
                startup,()=>{Options.AutoStart=!startup;Invalidate();});
            SelectRow(c,589,552,456,"Автоматическая смена обоев","period",
                new[]{"Выкл.","10 мин","30 мин","1 час"},cfg.Period,i=>{cfg.Period=i;studio.ResetPeriod();studio.Changed();});
            c.Label("Если в избранном хотя бы две сцены, чередуются они.",new RectangleF(589,625,462,28),13,Dim);
            c.Label("Umbra 2.1.1",new RectangleF(33,684,101,32),15,Theme.Text,1);
            c.Label("Обои работают офлайн. Для статусов нужна сеть.",new RectangleF(139,684,592,32),14,Sub);
            c.Label("Пробел — пауза просмотра      F11 — на весь экран      ←  → — выбор сцены",new RectangleF(33,715,790,23),13,Dim);
            var exit=new RectangleF(904,691,168,43);
            c.Box(exit,Hot("quit")?0x36313a:Soft,12);
            c.Label("Выйти из Umbra",exit,15,Theme.Text,1,1);
            Target("quit",exit,studio.Quit,"Закрыть приложение и вернуть фон Windows");
        }
        void SelectRow(Canvas c,float x,float y,float w,string title,string key,string[] labels,int chosen,Action<int> change){
            c.Label(title,new RectangleF(x,y,w,23),15,Theme.Text,1);
            var r=new RectangleF(x,y+30,w,39);
            c.Box(r,0x121318,11);
            float step=(w-6)/labels.Length;
            for(int j=0;j<labels.Length;j++){
                int k=j;
                var cell=new RectangleF(x+3+j*step,y+33,step,33);
                string id=key+j;
                if(chosen==j||Hot(id))c.Box(cell,chosen==j?0x35353d:0x26272f,9);
                c.Label(labels[j],cell,14,chosen==j?Accent:Sub,1,1);
                Target(id,cell,()=>change(k));
            }
        }
        void SwitchRow(Canvas c,float x,float y,float w,string title,string note,string id,bool enabled,Action action){
            var r=new RectangleF(x-5,y-3,w+10,63);
            if(Hot(id))c.Box(r,0xffffff,11,7);
            c.Label(title,new RectangleF(x,y,w-52,26),15,Theme.Text,1);
            c.Label(note,new RectangleF(x,y+26,w-45,24),13,Sub);
            c.Toggle(x+w-40,y+14,enabled,true,Hot(id));
            Target(id,r,action);
        }
    }
}
