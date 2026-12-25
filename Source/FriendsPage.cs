using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static Umbra.Theme;

namespace Umbra
{
    internal sealed partial class Gallery
    {
        Roster roster=>studio.Friends;
        Contact editing;
        Service selected;
        bool deleting,discovering;
        string message="";
        int readAt;
        TextBox profile,nickname,alias,keyInput;
        bool keyPage;
        Font boxFont;
        void InitContactFields(){
            TextBox Edit(int max,string title){
                var field=new TextBox{MaxLength=max,BorderStyle=BorderStyle.None,BackColor=ColorOf(0x101116),
                    ForeColor=ColorOf(Theme.Text),Visible=false,AccessibleName=title,ShortcutsEnabled=true};
                field.TextChanged+=(s,e)=>{message="";deleting=false;Invalidate();};
                field.GotFocus+=(s,e)=>{keyboard=false;Invalidate();};
                field.LostFocus+=(s,e)=>Invalidate();
                Controls.Add(field);
                return field;
            }
            profile=Edit(256,"Профиль Steam или сервер Discord");
            profile.TextChanged+=(s,e)=>{if(nickname!=null)nickname.AutoCompleteMode=AutoCompleteMode.None;};
            nickname=Edit(80,"Ник в виджете Discord");
            alias=Edit(32,"Имя на обоях");
            keyInput=Edit(64,"Ключ Steam Web API");keyInput.UseSystemPasswordChar=true;
            PlaceContactFields();
        }
        void PlaceContactFields(){
            if(profile==null)return;
            bool discord=selected==Service.Discord;
            if(boxFont==null||Math.Abs(boxFont.Size-15*Zoom)>.01){
                var previous=boxFont;
                boxFont=new Font("Segoe UI",15*Zoom,FontStyle.Regular,GraphicsUnit.Pixel);
                profile.Font=nickname.Font=alias.Font=keyInput.Font=boxFont;
                previous?.Dispose();
            }
            void Place(TextBox t,int y,bool show){
                t.Width=(int)(431*Zoom);t.Left=(int)Math.Round(600*Zoom);
                t.Top=(int)Math.Round((y+21)*Zoom-t.Height*.5f);
                t.Visible=FriendsPage&&show;
            }
            Place(profile,334,!keyPage);Place(nickname,411,discord&&!keyPage);Place(alias,discord?488:411,!keyPage);
            Place(keyInput,411,keyPage);
        }
        public void ClearSensitiveInput(){if(keyPage)KeyPanel(false);}
        void OpenContacts(){
            if(localPage)ChangePage(false);
            cameraPanel=effectPanel=Settings=false;
            FriendsPage=true;
            engine.DropPreview();
            ClearHover();PlaceContactFields();Invalidate();
        }
        void EditContact(Contact item,Service kind){
            keyPage=false;keyInput.Clear();
            editing=item;selected=item?.Kind??kind;
            profile.Text=item?.Input??"";
            nickname.Text=item?.Nick??"";alias.Text=item?.Alias??"";
            nickname.AutoCompleteMode=AutoCompleteMode.None;
            if(item?.Kind==Service.Discord)UseSuggestions(roster.Names(item.Account));
            message="";deleting=false;
            PlaceContactFields();ClearHover();Invalidate();
        }
        void UseSuggestions(string[] names){
            nickname.AutoCompleteMode=AutoCompleteMode.None;
            if(names.Length==0)return;
            var bag=new AutoCompleteStringCollection();bag.AddRange(names);
            nickname.AutoCompleteCustomSource=bag;
            nickname.AutoCompleteSource=AutoCompleteSource.CustomSource;
            nickname.AutoCompleteMode=AutoCompleteMode.SuggestAppend;
        }
        async void FindUsers(){
            if(discovering)return;
            try{
                var server=new Contact(Service.Discord,profile.Text,"…","");
                discovering=true;message="Читаю публичный виджет…";Invalidate();
                string note=await roster.Discover(server,engine.Now);
                if(IsDisposed||!FriendsPage||selected!=Service.Discord||profile.Text.Trim()!=server.Input&&
                    !profile.Text.Contains(server.Account))return;
                if(note.Length>0){message=note;return;}
                var choices=roster.Names(server.Account);
                UseSuggestions(choices);
                message="Ников в виджете — "+choices.Length+". Введите первые буквы.";
                nickname.Focus();
            }catch(FormatException e){message=e.Message;}
            catch{message="Не удалось загрузить ники из виджета.";}
            finally{discovering=false;if(!IsDisposed)Invalidate();}
        }
        void SaveContact(){
            try{
                if(keyPage){ApplyKey(false);return;}
                var item=new Contact(selected,profile.Text,nickname.Text,alias.Text);
                roster.Change(editing,item);
                studio.SyncPeople(true);
                readAt=Math.Max(0,roster.People.IndexOf(item)/5*5);
                EditContact(null,selected);
                message=roster.Enabled?"Сохранено. Первый опрос пройдёт без анимации.":"Сохранено. Проверка статусов выключена.";
                ActiveControl=null;
            }catch(FormatException e){message=e.Message;}
            Invalidate();
        }
        public void KeyPanel(bool show){
            keyInput.Clear();keyPage=show;deleting=false;message="";
            ActiveControl=null;
            PlaceContactFields();ClearHover();Invalidate();
            if(show)keyInput.Focus();
        }
        void ApplyKey(bool clear){
            if(!clear&&string.IsNullOrWhiteSpace(keyInput.Text)){
                message="Вставьте свой ключ или нажмите «Назад».";Invalidate();return;
            }
            if(clear&&!deleting){deleting=true;Invalidate();return;}
            try{
                roster.SetSteamKey(clear?"":keyInput.Text.Trim());
                KeyPanel(false);studio.SyncPeople(true);
                message=clear?"Ключ удалён. Возвращаемся к публичным профилям.":"Ключ сохранён для числовых SteamID64.";
            }catch(FormatException e){message=e.Message;Invalidate();}
        }
        void KeyContent(Canvas c){
            c.Label("Steam Web API",new RectangleF(588,201,308,39),21,Theme.Text,1);
            FriendButton(c,"backKey","Назад",new RectangleF(947,202,98,35),()=>KeyPanel(false));
            c.Label("По желанию можно использовать свой ключ Valve. Для числовых SteamID64 Umbra запросит статусы вместе. Обычные ссылки /id/ продолжат работать через публичные профили.",new RectangleF(589,253,453,102),15,Sub,0,0,true);
            c.Label(roster.HasSteamKey?"Ключ сохранён на этом ПК":"Сейчас ключ не используется",new RectangleF(589,344,455,28),14,roster.HasSteamKey?0x72d9a0:Dim,1);
            Input(c,keyInput,roster.HasSteamKey?"Заменить ключ":"Личный ключ Steam Web API",411,"newKey");
            c.Label("Не вводите пароль или код Steam Guard. Windows шифрует ключ для вашей учётной записи. Umbra передаёт ключ только серверу api.steampowered.com.",new RectangleF(589,466,454,76),14,Sub,0,0,true);
            c.Label(message,new RectangleF(589,544,455,47),14,Accent,0,0,true);
            if(roster.HasSteamKey)FriendButton(c,"clearKey",deleting?"Точно удалить?":"Удалить ключ",new RectangleF(588,593,168,45),()=>ApplyKey(true),false,true);
            FriendButton(c,"saveKey","Сохранить ключ",new RectangleF(roster.HasSteamKey?769:588,593,roster.HasSteamKey?276:457,45),()=>ApplyKey(false),true);
        }
        void ScrollContacts(int by){
            int pages=(roster.People.Count+4)/5;
            if(pages<2)return;
            readAt=5*((readAt/5+by+pages)%pages);
            ClearHover();Invalidate();
        }
        void Input(Canvas c,TextBox field,string label,int y,string key){
            var box=new RectangleF(588,y,457,42);
            c.Label(label,new RectangleF(589,y-29,456,24),14,Sub,1);
            c.Box(box,0x101116,10);
            c.Stroke(box,field.Focused?0xc88059:Stroke,10,1.1f);
            Target(key,box,()=>field.Focus());
            if(!Visible&&field!=keyInput)c.Label(field.Text,new RectangleF(601,y,430,42),15,Theme.Text);
        }
        void FriendButton(Canvas c,string id,string title,RectangleF r,Action action,bool primary=false,bool warn=false){
            c.Box(r,primary?(Hot(id)?0xffaf7b:Accent):warn?0x632f39:Hot(id)?0x363944:0x292b34,11);
            c.Label(title,r,15,primary?Dark:Theme.Text,primary?2:1,1);
            Target(id,r,action);
        }
        void Contacts(Canvas c){
            c.Label("Друзья",new RectangleF(32,81,285,53),33,Theme.Text,2);
            c.Label(roster.WhileOnline?"Показываем друзей по очереди, пока они в сети.":"Когда друг появляется в сети, сцена оживает на 13 секунд.",new RectangleF(34,136,531,27),15,Sub);
            var active=new RectangleF(586,98,230,44);
            var hide=new RectangleF(838,98,230,44);
            void Toggle(RectangleF r,string title,string key,bool on,bool privacy){
                c.Box(r,Hot(key)?Soft:Card,12);
                c.Label(title,new RectangleF(r.X+13,r.Y,r.Width-74,43),14,Theme.Text,1);
                c.Toggle(r.Right-54,r.Y+11,on,true,Hot(key));
                Target(key,r,()=>{
                    roster.Toggle(privacy);
                    if(!roster.Enabled)nickname.AutoCompleteMode=AutoCompleteMode.None;
                    studio.SyncPeople(true);
                    Invalidate();
                });
            }
            Toggle(active,"Проверять статусы","watch",roster.Enabled,false);
            Toggle(hide,"Скрыть имена","privacy",roster.Private,true);
            c.Box(new RectangleF(32,184,509,476),Card,17);
            c.Box(new RectangleF(563,184,509,476),Card,17);
            c.Label("Мой список",new RectangleF(56,201,170,41),21,Theme.Text,1);
            c.Label(roster.Enabled?roster.Online+" в сети":"Отключено",new RectangleF(217,202,130,41),14,roster.Enabled?0x72d9a0:Dim,1);
            FriendButton(c,"addFriend","+ Добавить",new RectangleF(391,204,126,37),()=>{EditContact(null,selected);profile.Focus();});
            c.Edge(56,254,517,254,Stroke);
            if(roster.People.Count==0){
                c.Dot(286,347,44,0x2d2726);
                c.Symbol("people",286,346,45,Accent);
                c.Label("Кого ждём?",new RectangleF(57,406,457,35),22,Theme.Text,1,1);
                c.Label("Добавьте открытый профиль Steam или ник из виджета вашего сервера Discord.",new RectangleF(92,456,386,56),15,Sub,0,1,true);
                c.Label("Пока список пуст, фоновых запросов нет.",new RectangleF(57,548,457,40),14,Dim,0,1);
            }
            readAt=Math.Min(readAt,Math.Max(0,(roster.People.Count-1)/5*5));
            for(int j=0;j<5&&readAt+j<roster.People.Count;j++){
                var person=roster.People[readAt+j];
                int y=263+j*69;
                string row="contact"+j;
                var r=new RectangleF(47,y,476,62);
                if(Hot(row)||editing==person)c.Box(r,editing==person?0x352c2a:Soft,11);
                int brand=person.Kind==Service.Steam?0x65bafa:0x9c98ff;
                c.Dot(75,y+31,18,brand,46);c.Label(person.Kind==Service.Steam?"S":"D",new RectangleF(58,y+13,34,34),16,brand,2,1);
                c.Label(person.Name,new RectangleF(105,y+6,213,25),16,Theme.Text,1);
                string seen=person.Checked==default?"":("  ·  "+person.Checked.ToString("HH:mm"));
                c.Label(person.Kind+seen,new RectangleF(105,y+31,210,22),13,Dim);
                int hue=!roster.Enabled?Dim:person.Last.Online?0x72d9a0:person.Last.State==Presence.Unknown?0xe9aa6b:Sub;
                c.Label(roster.Enabled?person.Last.Description:"Выключено",new RectangleF(290,y+9,174,42),13,hue,1,2);
                Target(row,new RectangleF(47,y,425,62),()=>EditContact(person,person.Kind),"Изменить контакт • "+person.Last.Description);
                string play="personDemo"+j;
                var playBox=new RectangleF(480,y+12,38,38);
                c.Box(playBox,Hot(play)?0x404550:Soft,11);
                c.Symbol("play",499,y+31,16,Hot(play)?Accent:Sub,true);
                Target(play,playBox,()=>TrySignal(person),"Проверить эффект с этим именем");
            }
            var stay=new RectangleF(55,610,231,39);
            c.Toggle(56,619,roster.WhileOnline,true,Hot("stay"));
            c.Label("Пока в сети",new RectangleF(108,610,178,39),14,Theme.Text,1);
            Target("stay",stay,()=>{roster.ToggleWhileOnline();studio.SyncPeople(true);Invalidate();},
                "Оставлять отметку на обоях, пока друг в сети. Несколько друзей сменяют друг друга каждые 20 секунд.");
            if(roster.People.Count>5){
                foreach(int i in new[]{-1,1}){
                    string key=i<0?"earlier":"later";
                    c.Symbol(i<0?"left":"right",i<0?370:501,630,18,Hot(key)?Accent:Sub);
                    Target(key,new RectangleF(i<0?352:483,612,36,36),()=>ScrollContacts(i));
                }
                c.Label((readAt/5+1)+" / "+((roster.People.Count+4)/5),new RectangleF(390,613,91,34),14,Sub,1,1);
            }
            bool discord=selected==Service.Discord;
            if(!keyPage){
            c.Label(editing==null?"Добавить друга":"Изменить контакт",new RectangleF(588,201,297,39),21,Theme.Text,1);
            if(editing!=null){
                c.Label("Отмена",new RectangleF(937,202,108,39),14,Sub,1,2);
                Target("cancelEdit",new RectangleF(937,202,108,39),()=>EditContact(null,selected));
            }
            for(int j=0;j<2;j++){
                var kind=(Service)j;
                string id="service"+j;
                var cell=new RectangleF(588+232*j,251,225,39);
                bool on=selected==kind;
                c.Box(cell,on?j==0?0x20394b:0x322f50:Hot(id)?0x2c2d36:0x111217,10);
                c.Label(kind.ToString(),cell,15,on?j==0?0x85cbfc:0xb7b5ff:Sub,1,1);
                Target(id,cell,()=>{if(kind!=selected)EditContact(null,kind);});
            }
            Input(c,profile,discord?"ID сервера или ссылка на канал":"Ссылка на профиль или SteamID64",334,"account");
            if(discord){
                Input(c,nickname,"Ник из виджета сервера",411,"nick");
                c.Label(discovering?"Загрузка…":"Подсказать ники",new RectangleF(850,381,195,26),13,Hot("discover")?Theme.Text:Accent,1,2);
                Target("discover",new RectangleF(873,380,172,26),FindUsers,"Загрузить открытый список с указанного сервера");
            }
            Input(c,alias,"Имя на обоях  ·  необязательно",discord?488:411,"alias");
            if(!discord){
                c.Label("Откройте профиль друга в Steam и скопируйте его адрес. Закрытые профили могут скрывать статус.",new RectangleF(589,463,449,43),14,Sub,0,0,true);
                string api=roster.HasSteamKey?"Ключ Steam сохранён  ·  Управление":"Steam Web API  ·  Необязательно";
                c.Label(api,new RectangleF(589,507,456,30),14,Hot("api")?Theme.Text:Accent,1);
                Target("api",new RectangleF(589,504,456,34),()=>KeyPanel(true));
            }
            string hint=discord?"Нужен включённый виджет. В нём видно до 100 участников.":"Ник берётся из профиля. Пароль и ключ не нужны.";
            c.Label(message!=""?message:hint,new RectangleF(589,544,455,47),14,message==""?Dim:Accent,0,0,true);
            if(editing!=null)
                FriendButton(c,"delete",deleting?"Точно удалить?":"Удалить",new RectangleF(588,593,168,45),()=>{
                    if(!deleting){deleting=true;return;}
                    roster.Change(editing,null);studio.SyncPeople(true);
                    EditContact(null,selected);engine.Refresh();
                },false,true);
            FriendButton(c,"saveFriend",editing==null?"Добавить в список":"Сохранить",new RectangleF(editing==null?588:769,593,editing==null?457:276,45),SaveContact,true);
             }else KeyContent(c);
            var item=Scene.Library[cfg.Current];
            c.Label(item.Title+"   /   "+Scene.Arrivals[cfg.Current],new RectangleF(34,674,764,30),16,Theme.Text,1);
            c.Label(roster.Error!=""?roster.Error:"Опрос открытых статусов. До 24 друзей. Список хранится на этом компьютере.",
                new RectangleF(34,705,788,30),13,roster.Error!=""?Accent:Sub);
            FriendButton(c,"testArrival","Проверить эффект",new RectangleF(850,682,222,47),()=>TrySignal(editing));
        }
    }
}
