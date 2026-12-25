using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Umbra
{
    internal sealed class Scene
    {
        public readonly string Id,Title,Note;
        public readonly int Group;
        public readonly int[] Colors;
        public readonly string[] Tones;
        public bool UsesIcons=>true;
        public Scene(string id,string title,int group,string note,string tones,params int[] colors){
            Id=id;Title=title;Note=note;Group=group;Tones=tones.Split('|'); Colors=colors;
        }
        public static readonly string[] Groups={"Все","Космос","Пейзажи","Абстракция","Избранное","Windows 11","Стили","Новые"};
        public static readonly string[] Gestures={
            "Гравитация","Сияние","Зонт","Корм","Струны","Лепестки","Спутник","Кисть высот","Песок","Подсветка",
            "Складки","Блик","Столкновения","Волны","Витраж","Ускорение","Стоп-кадр","Планктон","Наведение","Погладить кота",
            "Молния","Подсветка","Линза","Раскрытие","Распад","Сканер","Вихрь","Натяжение","Огни","Ветер","Цветение"
        };
        public static readonly string[] Effects={"Без эффекта","Северные искры","Дождь на стекле","Шлейф курсора","VHS-кассета","Светлячки","Призма","Снегопад","Метеорный поток","Объектив","Пиксель-арт"};
        public static readonly string[] Arrivals=new string[]{
            "Комета и световое эхо","Новое созвездие","Неоновая вывеска","Цветок кувшинки","Сияющая нить",
            "Бумажный журавлик","Спутник на орбите","Метка высоты","Воздушный шар","Зажигаются ячейки",
            "Лепесток из синего стекла","Вторая сфера","Радужный пузырь","Круги в бассейне","Витражная звезда",
            "Дорожный указатель","Строка терминала","Глубинный огонёк","Метка на радаре","Окно на мониторе"}.Concat(Enumerable.Repeat("Окно связи",11)).ToArray();
        public static readonly Scene[] Library={
            new Scene("Horizon","Чёрная дыра",1,"Взмах мыши затягивает искры по спирали к световому кольцу.","Янтарь|Лёд|Пульсар",0xff9348,0x56b5ff,0xd66df9),
            new Scene("Borealis","Полярная ночь",2,"Ведите мышью по небу или оставляйте круги на воде.","Изумруд|Малина|Иней",0x34e6ba,0xfe648e,0x90adff),
            new Scene("Rain","Неоновый дождь",2,"Курсор раскрывает неоновый зонт. Под ним дождь стихает.","Неон|Лагуна|Закат",0xf568bb,0x5bddf1,0xff934e),
            new Scene("Koi","Пруд с кои",2,"Оставьте корм движением мыши. Семь карпов плывут за ним.","Нефрит|Мёд|Индиго",0x48c1a8,0xf2bc6f,0x808ae9),
            new Scene("Silk","Световой шёлк",3,"Потяните за ленты движением мыши. Возле значков ткань изгибается.","Спектр|Лайм|Коралл",0x8e7bf8,0x80e293,0xff7060),
            new Scene("Ink","Цветение",2,"Курсор и значки меняют путь лепестков сакуры.","Бумага|Сепия|Сумерки",0xeee2ca,0xe5b781,0x5f7c96),
            new Scene("Orbit","На орбите",1,"Подведите курсор к планете. Спутник перейдёт на орбиту вокруг мыши.","Сапфир|Медь|Мята",0x68b6ff,0xdf7841,0x6adbb7),
            new Scene("Relief","Рельеф",3,"Рисуйте мышью горные хребты на карте высот.","Бирюза|Бронза|Сирень",0x59e5b3,0xfc9b58,0xbca3ff),
            new Scene("Dunes","Барханы",2,"Взмах мыши поднимает с гребней струйки золотого песка.","Закат|Рассвет|Ночь",0xff9446,0x7bbaff,0x7266d9),
            new Scene("Cells","Соты",3,"Плитки под значками и курсором опускаются, пропуская свет.","Искры|Плазма|Фуксия",0xf69b46,0x32bfff,0xf453ac),
            new Scene("Bloom","Bloom",5,"Объёмные складки медленно раскрываются и поворачиваются вслед за курсором.","День|Ночь|Ирис",0x2989ff,0x1635d0,0xad6cee),
            new Scene("Glow","Glow",5,"Свет плывёт по краю стеклянной сферы. Курсор передвигает источник света.","Индиго|Рубин|Полюс",0x705bff,0xfd5267,0x4fe9b6),
            new Scene("Aero","Frutiger Aero",6,"Стеклянный город и зелёные холмы. Пузыри отскакивают от мыши и иконок.","Лето|Лимон|Лагуна",0x43c9ff,0xaff348,0x1edcc7),
            new Scene("Atrium","Poolrooms",6,"Солнечные арки уходят вдаль. Проведите мышью по воде, чтобы пустить волну.","Бассейн|Розовый|Луна",0x4cd6d8,0xffae9d,0x3974d4),
            new Scene("Vesper","Вечерня",6,"Свет проходит сквозь готическую розу. Курсор направляет лучи в пустом зале.","Гранат|Сапфир|Золото",0xe34250,0x498cfa,0xf9aa3a),
            new Scene("Outrun","Outrun",6,"Пальмы мелькают у обочины. Мышь меняет полосу и скорость движения.","Майами|Малибу|Токио",0xf84398,0xff9139,0x814fff),
            new Scene("Glyph","Кодовый дождь",6,"Рамка курсора останавливает передний слой символов.","Фосфор|Амбра|Ультра",0x49ff8b,0xffbd49,0x40b8ff),
            new Scene("Abyss","Бездна",6,"Медузы пульсируют в глубине. Свет от курсора проявляет полупрозрачные щупальца.","Планктон|Орхидея|Коралл",0x43d3fb,0xb673ff,0xff7069),
            new Scene("Radar","Гидролокатор",6,"Луч сканирует подводный рельеф. Значки становятся целями, курсор задаёт направление.","Мята|Охра|Радар",0x39e8be,0xffb354,0x63acff),
            new Scene("Loft","После полуночи",6,"Уютный лофт над ночным городом. Погладьте кота курсором, и он прищурится.","Черника|Закат|Хвоя",0x9489ed,0xe68860,0x62baa3),
            new Scene("Storm","Перед грозой",2,"Проведите по тучам, чтобы вызвать молнию. На траве пробегают тени.","Графит|Осень|Гроза",0xaab7ca,0xefa972,0x8598ff),
            new Scene("Nimbus","Кучевые облака",2,"Проведите вдоль облаков. Свет заглянет за их кромку.","Серебро|Рассвет|Полюс",0xe6ecff,0xffb99e,0x80e2fb),
            new Scene("Quasar","Квазар",1,"Поднесите курсор к кольцу. Гравитация растянет свет в дуги.","Иней|Медь|Ультра",0x93caff,0xff9d59,0xae84ff),
            new Scene("Plume","Опал",3,"Разведите стеклянные лепестки движением мыши вверх и вниз.","Нефрит|Роза|Перламутр",0x73dad9,0xff959e,0xabacff),
            new Scene("Dove","Белый шум",3,"Наведите на птицу. Перья рассыпаются на знаки и собираются снова.","Мел|Лазурь|Мёд",0xeeeeee,0x67caff,0xffb465),
            new Scene("Relay","Позывной",6,"Двигайте мышь по вертикали, чтобы настроить частоту сканирования шлема.","Моно|Радар|Инфра",0xeeeeee,0x75ffc9,0xff584d),
            new Scene("Mercury","Жидкий металл",3,"Закручивайте хром движением мыши. Быстрый взмах оставляет вмятину.","Хром|Бронза|Титан",0xa5b1bd,0xcb936b,0x7385ef),
            new Scene("Lattice","Мембрана",3,"Курсор натягивает сетку, а быстрый взмах посылает по ней импульс.","Фарфор|Ток|Спектр",0xefefef,0x57eaff,0xee82ed),
            new Scene("Beacons","Три маяка",2,"Проведите между башнями, чтобы по очереди зажечь их свет.","Коралл|Полночь|Янтарь",0xff6b73,0x678bff,0xffb461),
            new Scene("Ronin","Ронин",2,"Взмах мыши поднимает траву и меняет направление ветра у горы.","Киноварь|Туман|Охра",0xff3c20,0x7fafde,0xf5ab45),
            new Scene("Vigil","После битвы",2,"Мышь перемещает солнечный блик по доспехам и раскрывает цветы.","Май|Лаванда|Лёд",0xffaf80,0xb68aff,0x96e7ff)
        };
        public static int Index(string id)=>Array.FindIndex(Library,s=>s.Id==id);
    }

    internal sealed class Options
    {
        public const int Revision=3;
        public static readonly int[] Frames={15,24,30,60};
        public static readonly double[] Scales={.5,.75,1};
        public static readonly float[] Speeds={.5f,1f,1.5f};
        public static readonly float[] Levels={.55f,.70f,.85f,1};
        public static readonly int[] Periods={0,10,30,60};
        public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Umbra");
        public static string FileName=>Path.Combine(Folder,"settings.ini");
        public bool UpgradeIcons;
        public string PreviewFile="",WallpaperFile="";
        public readonly List<string> Recent=new List<string>();
        public int Current=0,Active=-1,Rate=1,Quality=1,Tempo=1,Brightness=3,Period=0;
        public bool Pause=false,OnBattery=false,AutoPause=true,AllMonitors=true;
        public int Diameter=100,Roll=6,Opening=5,OffsetX=21,OffsetY=12;
        public void ResetHorizon(){Diameter=100;Roll=6;Opening=5;OffsetX=21;OffsetY=12;}
        public void ApplyHorizon(float[] p){
            p[176]=Diameter/100f;p[177]=(float)(Roll*Math.PI/180);p[178]=(float)(Opening*Math.PI/180);
            p[179]=OffsetX*.001f;p[180]=OffsetY*.001f;
        }
        public class Look {
            public bool Mouse=true,Icons=false,Favorite;
            public int Palette,Stack,Strength=2;
            public bool Has(int k)=>k==0?Stack==0:(Stack&(1<<(k-1)))!=0;
            public void Toggle(int k){
                Stack=k==0?0:Stack^(1<<(k-1));
                if(Has(3))Mouse=true;
            }
            public int Count=>Enumerable.Range(1,Scene.Effects.Length-1).Count(Has);
        }
        public readonly Look[] Looks=Scene.Library.Select(s=>new Look()).ToArray();
        public int Next(int dir,bool favorites) {
            var n=Looks.Length;
            int k=Active>=0?Active:Current;
            bool fav=favorites&&Looks.Count(l=>l.Favorite)>1;
            for(int i=1;i<=n;i++) {
                int j=(k+i*dir+n)%n;
                if(!fav||Looks[j].Favorite)return j;
            }
            return k;
        }
        static readonly string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        static string StartupCommand=>"\""+Application.ExecutablePath+"\" --tray";
        public static bool AutoStart {
            get {
                try {using(var key=Registry.CurrentUser.OpenSubKey(RunKey))return (key?.GetValue("Umbra") as string)==StartupCommand;}catch{return false;}
            }
            set {
                using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                    if(value)key.SetValue("Umbra",StartupCommand,RegistryValueKind.String);
                    else if((key.GetValue("Umbra") as string)==StartupCommand)key.DeleteValue("Umbra",false);
                }
            }
        }
        static int Value(Dictionary<string,string> map,string key,int min,int max,int fallback){
            return map.TryGetValue(key,out var s) && int.TryParse(s,out var n) && n>=min && n<=max?n:fallback;
        }
        public static Options Load(){
            var cfg=new Options();
            try {
                if(!File.Exists(FileName))return cfg;
                var map=new Dictionary<string,string>();
                foreach(string line in File.ReadAllLines(FileName,Encoding.UTF8)){
                    int eq=line.IndexOf('=');
                    if(eq>0)map[line.Substring(0,eq).Trim()]=line.Substring(eq+1).Trim();
                }
                cfg.UpgradeIcons=Value(map,"Version",1,2,0)>0;
                if(map.TryGetValue("Current",out string current))cfg.Current=Math.Max(0,Scene.Index(current));
                if(map.TryGetValue("Active",out string active))cfg.Active=Scene.Index(active);
                if(map.TryGetValue("Video",out var video)&&cfg.Active>=0){
                    if(File.Exists(video))cfg.WallpaperFile=video;
                    else if(video!="")cfg.Active=-1;
                }
                for(int n=0;n<10;n++)
                    if(map.TryGetValue("Recent"+n,out var path)&&File.Exists(path))cfg.Recent.Add(path);
                cfg.Diameter=Value(map,"Horizon.Size",70,125,100);
                cfg.Roll=Value(map,"Horizon.Roll",-35,35,6);
                cfg.Opening=Value(map,"Horizon.Opening",2,14,5);
                cfg.OffsetX=Value(map,"Horizon.OffsetX",-320,320,21);
                cfg.OffsetY=Value(map,"Horizon.OffsetY",-180,180,12);
                cfg.Rate=Value(map,"Rate",0,Frames.Length-1,1);
                cfg.Quality=Value(map,"Quality",0,Scales.Length-1,1);
                cfg.Tempo=Value(map,"Tempo",0,Speeds.Length-1,1);
                cfg.Brightness=Value(map,"Brightness",0,Levels.Length-1,3);
                cfg.Period=Value(map,"Period",0,Periods.Length-1,0);
                cfg.Pause=cfg.Active>=0&&Value(map,"Paused",0,1,0)==1;
                cfg.AutoPause=Value(map,"AutoPause",0,1,1)==1;
                cfg.OnBattery=Value(map,"OnBattery",0,1,0)==1;
                cfg.AllMonitors=Value(map,"AllMonitors",0,1,1)==1;
                for(int i=0;i<Scene.Library.Length;i++){
                    string key=Scene.Library[i].Id+".";
                    var look=cfg.Looks[i];
                    look.Palette=Value(map,key+"Palette",0,2,0);
                    look.Stack=Value(map,key+"Effects",0,(1<<(Scene.Effects.Length-1))-1,0);
                    look.Strength=Value(map,key+"Strength",1,3,2);
                    look.Mouse=Value(map,key+"Mouse",0,1,1)==1;
                    if(!look.Mouse&&look.Has(3))look.Toggle(3);
                    look.Icons=!cfg.UpgradeIcons&&Scene.Library[i].UsesIcons&&Value(map,key+"Icons",0,1,0)==1;
                    look.Favorite=Value(map,key+"Favorite",0,1,0)==1;
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return cfg;
        }
        public void Save() {
            var sb=new StringBuilder();
            void Put(string name,object value)=>sb.AppendLine(name+"="+(value is bool b?(b?"1":"0"):value.ToString()));
            Put("Version",Revision);Put("Current",Scene.Library[Current].Id);Put("Active",Active<0?"":Scene.Library[Active].Id);
            Put("Video",WallpaperFile);
            for(int n=0;n<Recent.Count;n++)Put("Recent"+n,Recent[n]);
            Put("Horizon.Size",Diameter);Put("Horizon.Roll",Roll);Put("Horizon.Opening",Opening);
            Put("Horizon.OffsetX",OffsetX);Put("Horizon.OffsetY",OffsetY);
            Put("Rate",Rate);Put("Quality",Quality);Put("Tempo",Tempo);Put("Brightness",Brightness);
            Put("Period",Period);Put("Paused",Pause);Put("AutoPause",AutoPause);Put("OnBattery",OnBattery);Put("AllMonitors",AllMonitors);
            for(int i=0;i<Looks.Length;i++){
                string key=Scene.Library[i].Id+".";
                var l=Looks[i];Put(key+"Palette",l.Palette);Put(key+"Mouse",l.Mouse);Put(key+"Icons",l.Icons);Put(key+"Favorite",l.Favorite);
                Put(key+"Effects",l.Stack);Put(key+"Strength",l.Strength);
            }
            Directory.CreateDirectory(Folder);
            string tmp=FileName+".tmp";
            File.WriteAllText(tmp,sb.ToString(),new UTF8Encoding(false));
            if(File.Exists(FileName))File.Replace(tmp,FileName,null);
            else File.Move(tmp,FileName);
        }
    }
}
