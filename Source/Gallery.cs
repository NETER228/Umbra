using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using static Umbra.Theme;

namespace Umbra
{
    internal sealed partial class Gallery : Form
    {
        public const int W=1104,H=764;
        static readonly RectangleF PictureBox=new RectangleF(32,85,606,341);
        readonly TypeBook fonts=new TypeBook();
        readonly Bitmap[] mini=new Bitmap[Scene.Library.Length];
        readonly int[] colors=Enumerable.Repeat(-1,Scene.Library.Length).ToArray();
        readonly Studio studio;
        Options cfg=>studio.Config;
        Engine engine=>studio.Engine;
        public bool PreviewPaused;
        public bool Settings,FriendsPage;
        bool effectPanel;
        int sheet;
        int PerSheet=>Group==0?8:Group==7?6:10;
        public int Group;
        public float Zoom {get;private set;}
        public bool CanPaint=>Visible&&WindowState!=FormWindowState.Minimized&&!IsDisposed;
        public bool ShowPreview=>(!localPage||HasFile)&&CanPaint&&!Settings&&!FriendsPage&&!studio.Full;
        bool moving,keyboard,booted,exiting;
        Point anchor;
        readonly ToolTip help=new ToolTip{InitialDelay=540,ReshowDelay=140,AutoPopDelay=4200,ShowAlways=true};
        readonly List<Hit> hits=new List<Hit>();
        string hot="",pressed="",focus="";
        sealed class Hit
        {
            public string Key,Tip;
            public RectangleF Box;
            public Action Run;
        }
        public Gallery(Studio app,float zoom=0){
            studio=app;Text="Umbra — Живые обои";
            FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;
            Icon=app.Logo;
            StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;
            KeyPreview=true;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            BackColor=ColorOf(Bg);
            var screen=Screen.PrimaryScreen;
            Rectangle work=screen.WorkingArea;
            uint dpi=Win.GetDpiForWindow(Win.FindWindow("Progman",null));
            if(dpi<72)dpi=96;
            LayoutFor(work,zoom>0?zoom:dpi/96f,true);
            InitContactFields();EnableFiles();booted=true;
        }
        protected override CreateParams CreateParams {
            get {
                var cp=base.CreateParams;
                cp.Style|=0x20000; // WS_MINIMIZEBOX: restore by clicking the taskbar button
                cp.ClassStyle|=0x20000;
                return cp;
            }
        }
        void LayoutFor(Rectangle work,float preferred,bool center){
            Zoom=Math.Min(preferred,Math.Min((work.Width-24f)/W,(work.Height-24f)/H));
            int w=(int)Math.Round(W*Zoom),h=(int)Math.Round(H*Zoom);
            ClientSize=new Size(w,h);
            if(center)Location=new Point(work.X+(work.Width-w)/2,work.Y+(work.Height-h)/2);
            var old=Region;
            using(var path=Round(new RectangleF(0,0,w,h),18*Zoom)) Region=new Region(path);
            old?.Dispose();
            if(booted)PlaceContactFields();
        }
        public void Reposition(){
            var area=Screen.FromControl(this).WorkingArea;
            LayoutFor(area,Math.Max(96,DeviceDpi)/96f,true);
        }
        protected override void OnDpiChanged(DpiChangedEventArgs e) {
            base.OnDpiChanged(e);
            if(!booted)return;
            LayoutFor(Screen.FromRectangle(e.SuggestedRectangle).WorkingArea,e.DeviceDpiNew/96f,true);
            engine.Refresh();Invalidate();
        }
        public Rectangle PreviewRect => Rectangle.Round(new RectangleF(PictureBox.X*Zoom,PictureBox.Y*Zoom,PictureBox.Width*Zoom,PictureBox.Height*Zoom));
        public Rectangle PreviewScreenRect => ShowPreview?RectangleToScreen(PreviewRect):Rectangle.Empty;
        public void RenderChanged(){
            if(!ShowPreview)return;
            var r=PreviewRect;r.Inflate(2,2);
            Invalidate(r,false);
        }
        public void LoadPreviews(){
            for(int i=Scene.Library.Length-1;i>=0;i--) {
#if DIAGNOSTICS
                if(!engine.Painter.Names.Contains(Scene.Library[i].Id))throw new InvalidOperationException("Отсутствует шейдер "+Scene.Library[i].Id);
#endif
                LoadPreview(i);
            }
        }
        void LoadPreview(int i) {
            if(colors[i]==cfg.Looks[i].Palette&&mini[i]!=null)return;
            var bmp=engine.Painter.Image(Scene.Library[i].Id,416,234,5,cfg.Looks[i].Palette,null,cfg);
            mini[i]?.Dispose();mini[i]=bmp;colors[i]=cfg.Looks[i].Palette;
        }
        void Target(string key,RectangleF r,Action action,string tip=""){
            hits.Add(new Hit{Key=key,Box=r,Run=action,Tip=tip});
        }
        bool Hot(string id)=>id==hot;
        Hit HitAt(Point p)=>hits.LastOrDefault(a=>a.Box.Contains(p.X/Zoom,p.Y/Zoom));
        void SetHover(Hit hit){
            string key=hit?.Key??"";
            if(key==hot)return;
            hot=key;
            Cursor=key.Length==0?Cursors.Default:Cursors.Hand;
            help.SetToolTip(this,hit?.Tip??"");Invalidate();
        }
        public void ClearHover(){SetHover(null);pressed="";focus="";keyboard=false;}
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(dragParam!=null){Drag(e.Location);return;}
            if(moving){ var p=Cursor.Position;Location=new Point(p.X-anchor.X,p.Y-anchor.Y);return;}
            keyboard=false;SetHover(HitAt(e.Location));
            if(CameraVisible&&hot=="")Cursor=PreviewRect.Contains(e.Location)?Cursors.SizeAll:Cursors.Default;
        }
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);SetHover(null);}
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left)return;
            if(FriendsPage&&ActiveControl!=null)ActiveControl=null;
            var h=HitAt(e.Location);
            if(StartDrag(e.Location,h))return;
            if(h==null&&e.Y<76*Zoom){anchor=e.Location;moving=true;Capture=true;return;}
            pressed=focus=h?.Key??"";
            if(pressed!="")Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);
            if(dragParam!=null){Drag(e.Location);FinishDrag();return;}
            if(moving){moving=false;Capture=false;return;}
            if(e.Button!=MouseButtons.Left)return;
            var hit=HitAt(e.Location);string key=pressed;pressed="";
            if(hit!=null&&key==hit.Key)studio.Guard(hit.Run);
            Invalidate();
        }
        protected override void OnMouseCaptureChanged(EventArgs e) {
            base.OnMouseCaptureChanged(e);if(!Capture){moving=false;FinishDrag();}
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e) {
            base.OnMouseDoubleClick(e);
            if(ShowPreview&&!CameraVisible&&PreviewRect.Contains(e.Location)&&HitAt(e.Location)==null)studio.Guard(studio.Expand);
        }
        protected override void OnMouseWheel(MouseEventArgs e) {
            base.OnMouseWheel(e);
            if(e.Delta==0||Settings||localPage)return;
            int by=e.Delta>0?-1:1;
            if(FriendsPage){ScrollContacts(by);return;}
            if(e.Y>440*Zoom)TurnSheet(by);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key) {
            if(key==(Keys.Control|Keys.O)){studio.Guard(Browse);return true;}
            if(localPage&&key==Keys.Escape){ChangePage(false);return true;}
            if(localPage&&!HasFile&&(key==Keys.Enter||key==Keys.F11||key==Keys.Space)){studio.Guard(Browse);return true;}
            if(FriendsPage){
                if(key==Keys.Escape){if(keyPage)KeyPanel(false);else ChangePage(false);return true;}
                if(ActiveControl is TextBox){
                    if(key==Keys.Enter){studio.Guard(SaveContact);return true;}
                    return base.ProcessCmdKey(ref msg,key);
                }
            }
            if(effectPanel&&key==Keys.Escape){SetEffects(false);return true;}
            if(!localPage&&!Settings&&!FriendsPage&&(key==Keys.PageDown||key==Keys.PageUp)){
                TurnSheet(key==Keys.PageDown?1:-1);return true;
            }
            if(key==Keys.Tab||key==(Keys.Shift|Keys.Tab)){
                if(hits.Count<1)return true;
                int index=hits.FindIndex(h=>h.Key==focus);
                int step=key==Keys.Tab?1:-1;
                focus=hits[(Math.Max(-1,index)+step+hits.Count)%hits.Count].Key;
                keyboard=true;Invalidate();return true;
            }
            if(key==Keys.Enter&&keyboard) {
                Hit h=hits.FirstOrDefault(b=>b.Key==focus);
                if(h!=null){studio.Guard(h.Run);return true;}
            }
            if(CameraVisible&&key==Keys.Escape){OpenCamera(false);return true;}
            if(CameraVisible&&keyboard&&focus.StartsWith("bar.")&&(key==Keys.Left||key==Keys.Right)){
                StepValue(focus,key==Keys.Left?-1:1);return true;
            }
            if(key==Keys.Escape){if(Settings){ChangePage(false);}else studio.HideWindow();return true;}
            if(!Settings&&!FriendsPage){
                if(!localPage&&(key==Keys.Left||key==Keys.Right)){
                    var ids=VisibleCards();if(ids.Length==0)return true;
                    int i=Array.IndexOf(ids,cfg.Current);
                    int n=(i+(key==Keys.Left?-1:1)+ids.Length)%ids.Length;
                    SelectScene(ids[n]);return true;
                }
                if(key==Keys.F11){studio.Guard(studio.Expand);return true;}
                if(key==Keys.Space){TogglePreview();return true;}
                if(key==Keys.Enter){if(CameraVisible)OpenCamera(false);else studio.Guard(()=>studio.Apply(cfg.Current,cfg.PreviewFile));return true;}
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        public void Quit(){exiting=true;Close();}
        protected override void OnFormClosing(FormClosingEventArgs e) {
            if(!exiting&&e.CloseReason==CloseReason.UserClosing&&cfg.Active>=0) {
                e.Cancel=true;studio.HideWindow();return;
            }
            base.OnFormClosing(e);
        }
        protected override void OnResize(EventArgs e){
            base.OnResize(e);
            if(booted&&WindowState==FormWindowState.Minimized){engine.DropPreview();ClearSensitiveInput();}
            if(booted)engine.Refresh();
        }
        protected override void Dispose(bool disposing) {
            if(disposing){
                foreach(var bmp in mini)bmp?.Dispose();
                fonts.Dispose();help.Dispose();boxFont?.Dispose();
            }
            base.Dispose(disposing);
        }
        public void SelectScene(int i) {
            if(localPage||FriendsPage)ChangePage(false);
            cameraPanel=effectPanel=false;cfg.Current=i;PreviewPaused=false;
            FollowScene();
            if(Settings)Settings=false;
            engine.DropPreview();
            studio.Changed();ClearHover();Invalidate();
        }
        public void ChangePage(bool settings) {
            if(HasFile){cfg.PreviewFile="";engine.DropPreview();}
            localPage=false;
            cameraPanel=effectPanel=false;Settings=settings;FriendsPage=false;
            if(keyPage)KeyPanel(false);
            PlaceContactFields();ClearHover();engine.Refresh();
            if(settings)engine.DropPreview();
            Invalidate();
        }
        void TogglePreview(){PreviewPaused=!PreviewPaused;engine.Refresh();Invalidate();}
        int[] VisibleCards()=>Enumerable.Range(0,Scene.Library.Length).Where(i=>Group==0||Group==7&&i>=20||Scene.Library[i].Group==Group||Group==4&&cfg.Looks[i].Favorite)
            .OrderBy(i=>i>=20?i-20:i<10?100+i:i+10).ToArray();
        public void FollowScene(){
            localPage=false;
            int index=Array.IndexOf(VisibleCards(),cfg.Current);
            if(index<0){Group=0;index=Array.IndexOf(VisibleCards(),cfg.Current);}
            sheet=Math.Max(0,index/PerSheet);
        }
        void TurnSheet(int by){
            int n=(VisibleCards().Length+PerSheet-1)/PerSheet;
            if(n<=1)return;
            sheet=(sheet+n+by)%n;
            ClearHover();Invalidate();
        }

        public long FullPaintCount,PartPaintCount;
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            var clip=e.ClipRectangle;
            var preview=PreviewRect;preview.Inflate(3,3);
            if(!Settings&&!FriendsPage&&preview.Contains(clip)&&hits.Count>0){
                PartPaintCount++;
                var state=e.Graphics.Save();
                DrawPreview(new Canvas(e.Graphics,fonts,Zoom),false);
                e.Graphics.Restore(state);return;
            }
            FullPaintCount++;DrawAll(e.Graphics);
        }
        public void Snapshot(string file){
            using(var b=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(b))DrawAll(g);
                b.Save(file,ImageFormat.Png);
            }
        }
        void DrawAll(Graphics g) {
            hits.Clear();var state=g.Save();
            var c=new Canvas(g,fonts,Zoom);
            c.Box(new RectangleF(0,0,W,H),Bg,17);
            Header(c);
            if(Settings)SettingsBody(c);else if(FriendsPage)Contacts(c);else{
                DrawPreview(c,true);
                if(localPage)LocalBody(c);
                else{
                    if(CameraVisible)Camera(c);else if(effectPanel)Effects(c);else Details(c);
                    Collection(c);
                }
            }
            c.Stroke(new RectangleF(.6f,.6f,W-1.2f,H-1.2f),0x34353a,17,1.1f);
            if(keyboard){
                var h=hits.FirstOrDefault(a=>a.Key==focus);
                if(h!=null){var b=h.Box;b.Inflate(2,2);c.Stroke(b,0xf5c5a5,9,1.4f);}
            }
            g.Restore(state);
        }
        void Header(Canvas c) {
            c.Symbol("logo",52,37,42,Accent);
            c.Label("Umbra",new RectangleF(82,13,121,44),27,Theme.Text,2);
            c.Edge(197,23,197,52,Stroke);
            string[] labels={"Галерея","Настройки","Друзья"};
            for(int i=0;i<3;i++){
                bool on=i==2?FriendsPage:i==1?Settings:!Settings&&!FriendsPage&&!localPage;string key="page"+i;
                var r=new RectangleF(i==0?220:i==2?346:486,18,i==0?118:i==2?132:144,38);
                if(on||Hot(key))c.Box(r,on?Soft:Card,11);
                int tint=on?Theme.Text:(Hot(key)?Theme.Text:Sub);
                c.Symbol(i==0?"tiles":i==2?"people":"tune",r.X+21,37,17,on?Accent:tint);
                c.Label(labels[i],new RectangleF(r.X+39,r.Y,r.Width-40,37),15,tint,1);
                if(i==2&&studio.Friends.Online>0)c.Dot(r.Right-16,37,4,0x6edd9c);
                int k=i;Target(key,r,()=>{if(k==2)OpenContacts();else ChangePage(k==1);});
            }
            var files=new RectangleF(635,18,128,38);
            if(localPage||Hot("files"))c.Box(files,localPage?Soft:Card,11);
            c.Label("+  Мои обои",files,15,localPage?Accent:Theme.Text,1,1);
            Target("files",files,LocalPage,"Видео и GIF с компьютера • Ctrl + O");
            if(cfg.Active>=0){
                bool paused=cfg.Pause||engine.PowerPause||engine.AllCovered;
                var r=new RectangleF(770,18,192,38);
                if(Hot("status"))c.Box(r,Card,11);
                string status=cfg.Pause?"На паузе":engine.PowerPause?"Пауза от батареи":engine.AllCovered?"Автопауза":"На рабочем столе";
                c.Dot(781,37,4,paused?Accent:0x72d9a0);
                c.Label(status,new RectangleF(792,18,140,37),13,Sub,1);
                c.Symbol(cfg.Pause?"play":"pause",946,37,17,Hot("status")?Accent:Sub,true);
                Target("status",r,studio.Pause,cfg.Pause?"Продолжить показ обоев":"Приостановить обои");
            }
            c.Edge(973,25,973,50,Stroke);
            TopButton(c,"dash",1007,()=>WindowState=FormWindowState.Minimized,"Свернуть");
            TopButton(c,"cross",1057,()=>Close(),cfg.Active>=0?"Скрыть в трей":"Закрыть Umbra");
        }
        void TopButton(Canvas c,string id,float x,Action action,string tip){
            var r=new RectangleF(x-19,18,38,38);
            if(Hot(id))c.Box(r,id=="cross"?0xab4142:Soft,10);
            c.Symbol(id,x,37,19,Hot(id)?Theme.Text:Sub,false,1.66f);Target(id,r,action,tip);
        }
        void DrawPreview(Canvas c,bool events) {
            if(localPage&&!HasFile){EmptyPreview(c,events);return;}
            var r=PictureBox;
            c.Box(r,0x08090c,16);
            Bitmap img=engine.Small?.Image??(localPage?null:mini[cfg.Current]);
            if(engine.Small?.Image!=null)c.NativeFrame(img,PreviewRect,16*Zoom);
            else if(img!=null)c.Picture(img,r,16);
            c.Stroke(r,0xffffff,16,1,29);
            var left=new RectangleF(r.X+15,r.Bottom-51,37,37);
            var right=new RectangleF(r.Right-52,r.Bottom-51,37,37);
            c.Box(left,0x0a0c12,11,Hot("preview")?236:157);
            c.Box(right,0x0a0c12,11,Hot("expand")?236:157);
            c.Symbol(PreviewPaused?"play":"pause",left.X+18.5f,left.Y+18.5f,18,Theme.Text,true);
            c.Symbol("expand",right.X+18.5f,right.Y+18.5f,18,Theme.Text,false,2.1f);
            if(localPage){
                if(events){
                    Target("preview",left,TogglePreview,"Пауза просмотра • Пробел");
                    Target("expand",right,studio.Expand,"На весь экран • F11");
                }
                return;
            }
            if(cfg.Current==0){
                var edit=new RectangleF(left.Right+8,left.Y,135,37);
                c.Box(edit,0x090c13,11,Hot("camera")||CameraVisible?227:162);
                c.Symbol("tune",edit.X+20,edit.Y+18.5f,17,CameraVisible?Accent:Theme.Text);
                c.Label(CameraVisible?"Свернуть":"Настроить",new RectangleF(edit.X+37,edit.Y,96,36),14,Theme.Text,1);
                if(events)Target("camera",edit,()=>OpenCamera(!CameraVisible),"Положение, размер и наклон диска");
            }
            var fx=new RectangleF(cfg.Current==0?235:92,left.Y,118,37);
            var test=new RectangleF(fx.Right+8,left.Y,151,37);
            int f=cfg.Looks[cfg.Current].Stack;
            c.Box(fx,0x090c13,11,Hot("effects")||effectPanel?234:172);
            c.Symbol("spark",fx.X+18,fx.Y+18.5f,17,f>0||effectPanel?Accent:Theme.Text);
            c.Label("Эффекты",new RectangleF(fx.X+33,fx.Y,82,36),14,f>0?Accent:Theme.Text,1);
            c.Box(test,0x090c13,11,Hot("try")?234:172);
            c.Symbol("people",test.X+20,test.Y+18.5f,18,Theme.Text);
            c.Label("Друг в сети",new RectangleF(test.X+37,test.Y,110,36),14,Theme.Text,1);
            if(events){
                Target("effects",fx,()=>SetEffects(!effectPanel),"Дополнительные эффекты для этих обоев");
                Target("try",test,()=>TrySignal(null),"Проверить появление друга • "+Scene.Arrivals[cfg.Current]);
                Target("preview",left,TogglePreview,PreviewPaused?"Продолжить просмотр • Пробел":"Пауза просмотра • Пробел");
                Target("expand",right,studio.Expand,"На весь экран • F11");
            }
        }
        void Details(Canvas c) {
            const float x=674,w=398;
            int idx=cfg.Current;
            var item=Scene.Library[idx]; var look=cfg.Looks[idx];
            bool current=cfg.Active==idx&&cfg.WallpaperFile=="";
            string category=Scene.Groups[item.Group].ToUpperInvariant();
            if(idx==0)category+="   /   ДЛЯ NeTeR";
            c.Symbol("spark",x+8,99,16,Accent);
            c.Label(category,new RectangleF(x+23,86,w-75,25),12,Accent,2);
            c.Label(item.Title,new RectangleF(x,111,w-37,48),34,Theme.Text,2);
            var favorite=new RectangleF(x+w-39,90,39,39);
            c.Box(favorite,Hot("like")?Soft:Card,12);
            c.Symbol("heart",favorite.X+19.5f,favorite.Y+20,21,look.Favorite?Accent:Sub,look.Favorite);
            Target("like",favorite,()=>{look.Favorite=!look.Favorite;studio.Changed();},look.Favorite?"Убрать из избранного":"В избранное");
            c.Label(item.Note,new RectangleF(x,164,w,49),15,Sub,0,0,true);
            c.Label("Палитра",new RectangleF(x,218,122,34),15,Theme.Text,1);
            c.Label(item.Tones[look.Palette],new RectangleF(x+116,218,w-247,34),14,Sub,0,2);
            for(int i=0;i<3;i++){
                float sx=x+w-96+40*i;
                var chip=new RectangleF(sx-13,222,26,26);
                string id="color"+i;
                if(i==look.Palette||Hot(id))c.Stroke(new RectangleF(sx-16.5f,218.5f,33,33),i==look.Palette?Theme.Text:Dim,17,1.6f);
                c.Dot(sx,235,12.4f,item.Colors[i]);
                if(i==look.Palette)c.Symbol("check",sx,235,15,0x1a1618);
                int number=i;
                chip.Inflate(5,6);
                Target(id,chip,()=>{look.Palette=number;LoadPreview(idx);studio.Changed();},item.Tones[i]);
            }
            c.Edge(x,263,x+w,263,0x292a31);
            DrawSwitch(c,"mouse","Реакция на мышь",x,268,w,look.Mouse,true,()=>{look.Mouse=!look.Mouse;if(!look.Mouse&&look.Has(3))look.Toggle(3);studio.Changed();},look.Mouse?Scene.Gestures[idx]:"");
            string note=engine.Icons.Latest.Error?"Недоступно":(item.UsesIcons&&look.Icons?"Значков  "+engine.Icons.Latest.Points.Length:"");
            DrawSwitch(c,"tiles","Учитывать значки",x,310,w,look.Icons,item.UsesIcons,()=>{look.Icons=!look.Icons;studio.Changed();},note);
            var apply=new RectangleF(x,373,w,53);
            int tint=current?Theme.Text:Dark;
            if(current) {
                c.Box(apply,Hot("apply")?0x36343a:Soft,14);
                c.Stroke(apply,0x45464c,14);
            } else c.Grad(apply,Hot("apply")?0xffba82:0xffa668,Hot("apply")?0xff985b:0xff824e,14,255,255,false);
            if(pressed=="apply")c.Box(apply,0x000000,14,41);
            c.Symbol(current?"stop":"screen",x+(current?130:106),400,21,tint,current,2);
            c.Label(current?"Снять обои":"Установить обои",new RectangleF(x+27,373,w-26,52),17,tint,2,1);
            Target("apply",apply,()=>{if(current)studio.Remove();else studio.Apply(idx);});
        }
        void DrawSwitch(Canvas c,string id,string label,float x,float y,float width,bool on,bool enabled,Action action,string info=""){
            var r=new RectangleF(x,y,width,41);
            if(enabled&&Hot(id)){var bg=r;bg.Inflate(6,0);c.Box(bg,0xffffff,10,9);}
            c.Symbol(id,x+10,y+20.5f,19,enabled?Sub:Dim);
            c.Label(label,new RectangleF(x+32,y,width-139,41),15,enabled?Theme.Text:Dim,1);
            c.Label(enabled?info:"Нет эффекта",new RectangleF(x+width-173,y,117,41),13,Dim,0,2);
            c.Toggle(x+width-40,y+9.5f,on,enabled,Hot(id));
            if(enabled)Target(id,r,action);
        }
        void Collection(Canvas c) {
            int[] items=VisibleCards();
            c.Label("Коллекция",new RectangleF(32,447,147,44),23,Theme.Text,2);
            c.Box(new RectangleF(171,458,33,24),Soft,9);
            c.Label(items.Length.ToString(),new RectangleF(171,457,33,25),13,Sub,1,1);
            int pages=(items.Length+PerSheet-1)/PerSheet;
            sheet=Math.Max(0,Math.Min(sheet,pages-1));
            if(pages>1){
                SheetButton(c,219,-1);SheetButton(c,311,1);
                c.Label((sheet+1)+" / "+pages,new RectangleF(255,451,52,36),14,Sub,1,1);
            }
            float x=1072;
            float[] widths={56,83,97,111,42,108,71,73};
            foreach(int i in new[]{4,3,2,1,6,5,7,0}){
                x-=widths[i];
                var b=new RectangleF(x,452,widths[i],35);
                string key="filter"+i;
                if(Group==i||Hot(key))c.Box(b,Group==i?0x303139:Card,11);
                int tone=Group==i?Theme.Text:Sub;
                if(i==4)c.Symbol("heart",x+23,470,18,Group==4?Accent:Sub,Group==4);
                else c.Label(Scene.Groups[i],b,14,tone,1,1);
                int k=i;Target(key,b,()=>{Group=k;sheet=0;ClearHover();Invalidate();},i==4?"Избранное":"");
                x-=6;
            }
            if(items.Length==0){
                c.Box(new RectangleF(32,505,1040,226),Card,15);
                c.Symbol("heart",552,580,29,Accent);
                c.Label("Здесь будут избранные обои",new RectangleF(32,610,1040,31),18,Theme.Text,1,1);
                c.Label("Нажмите на сердце рядом с названием сцены.",new RectangleF(32,641,1040,26),14,Sub,0,1);
            }
            items=items.Skip(sheet*PerSheet).Take(PerSheet).ToArray();
            for(int n=0;n<items.Length;n++){
                int i=items[n];var scene=Scene.Library[i];string key="wall"+i;
                int columns=PerSheet/2;
                float pitch=1055f/columns;
                var r=new RectangleF(32+(n%columns)*pitch,504+(n/columns)*125,pitch-15,110);
                bool selected=i==cfg.Current;
                if(selected||Hot(key)){
                    var b=r;b.Inflate(3.1f,3.1f);c.Stroke(b,selected?Accent:0x848692,15,selected?2.1f:1.55f);
                }
                c.Box(r,Card,12);
                if(mini[i]!=null)c.Picture(mini[i],r,12);
                var state=c.G.Save();
                using(var mask=Round(r,12)){
                    c.G.SetClip(mask,CombineMode.Intersect);
                    c.Grad(new RectangleF(r.X-.5f,r.Y+45,r.Width+1,r.Height-44),0x050608,0x050608,0,0,240);
                }
                c.G.Restore(state);
                c.Label(scene.Title,new RectangleF(r.X+13,r.Bottom-34,r.Width-22,27),15,0xffffff,1);
                if(selected){
                    c.Dot(r.Right-20,r.Y+20,11.3f,Accent);
                    c.Symbol("check",r.Right-20,r.Y+20,15,Dark);
                }else if(cfg.Looks[i].Favorite){
                    c.Dot(r.Right-20,r.Y+20,12,0x0f1012,191);
                    c.Symbol("heart",r.Right-20,r.Y+20,14,Accent,true);
                }
                if(i==cfg.Active&&cfg.WallpaperFile==""){
                    c.Dot(r.X+16,r.Y+16,7,0x101116,201);c.Dot(r.X+16,r.Y+16,3.7f,0x75e7a6);
                }
                Target(key,r,()=>SelectScene(i),scene.Title);
            }
        }
    }
}
