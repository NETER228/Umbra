using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Timer=System.Windows.Forms.Timer;

namespace Umbra
{
    internal sealed class FullWindow : Form
    {
        public FullWindow(Screen screen,Icon logo) {
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.None;Bounds=screen.Bounds;BackColor=Color.Black;
            Text="Umbra — Просмотр • Esc для выхода";Icon=logo;
            ShowInTaskbar=false;KeyPreview=true;
        }
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnKeyDown(KeyEventArgs e) {
            if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.F11||e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space)Close();
            else base.OnKeyDown(e);
        }
        protected override void OnMouseDown(MouseEventArgs e){Close();}
        protected override void OnDeactivate(EventArgs e){base.OnDeactivate(e);if(Visible)BeginInvoke((Action)Close);}
    }

    internal sealed class Studio : IDisposable
    {
        public readonly Options Config;
        public readonly Engine Engine;
        public readonly Roster Friends;
        public readonly Icon Logo;
        public readonly Gallery Gallery;
        public bool Full=>expanded!=null;
        FullWindow expanded;
        NotifyIcon tray;
        ContextMenuStrip menu;
        ToolStripMenuItem play,remove,next,scenes;
        readonly Timer timer=new Timer{Interval=10};
        readonly EventWaitHandle request;
        readonly bool tests;
        bool disposed,inTick,showingError,warnedAboutSave,closing,ready,wasPaused,firstHide=true;
        int previousCount=-1,failures;
        double retryAt,updateAt,cycleAt,relayoutAt;
        bool thumbnailsLoaded,previewCovered;
        double nextPreviewCheck;
        public Studio(Options config,EventWaitHandle signal,bool testing=false,float zoom=0){
            Config=config;request=signal;tests=testing;
            using(var stream=typeof(Studio).Assembly.GetManifestResourceStream("AppIcon"))
            using(var symbol=new Icon(stream,32,32))Logo=(Icon)symbol.Clone();
            Engine=new Engine(config);
            Friends=new Roster(testing);
            Gallery=new Gallery(this,zoom);
            Engine.PreviewError+=e=>{Gallery.Invalidate();Problem(e);};
            Gallery.FormClosed+=(s,e)=>{closing=true;if(!tests)Application.ExitThread();};
            if(!testing) {
                CreateTray();
                SystemEvents.DisplaySettingsChanged+=DisplayChanged;
                SystemEvents.SessionSwitch+=Switched;
                SystemEvents.PowerModeChanged+=PowerChanged;
                Application.ThreadException+=ThreadError;
                timer.Tick+=Tick;
            }
        }
        public void EnsureImages(){
            if(thumbnailsLoaded)return;
            Gallery.LoadPreviews();
            thumbnailsLoaded=true;
        }
        public void Run(bool hidden) {
            if(Config.Active>=0) {
                try {Engine.Attach();}
                catch(Exception e){ScheduleRetry(e);}
            }
            if(!hidden)ShowWindow();
            else {var unused=Gallery.Handle;}
            if(Config.UpgradeIcons)Changed();
            ResetPeriod();
            ready=true;timer.Start();
            Application.Run();
        }
        public void ShowWindow(){
            if(disposed||closing)return;
            if(Full){expanded.Activate();return;}
            EnsureImages();
            Gallery.Show();
            Gallery.WindowState=FormWindowState.Normal;
            Gallery.Activate(); Gallery.BringToFront();Win.SetForegroundWindow(Gallery.Handle);
            previewCovered=false;nextPreviewCheck=0;
            Engine.Refresh(); Gallery.Invalidate();
        }
        public void HideWindow(){
            Gallery.ClearSensitiveInput();
            if(Config.Active<0){Gallery.WindowState=FormWindowState.Minimized;return;}
            Gallery.Hide();Engine.DropPreview();
            Engine.Painter.Trim(Scene.Library[Config.Active].Id);
            if(firstHide && tray!=null){
                firstHide=false;
                tray.ShowBalloonTip(2200,"Umbra","Обои продолжают работать. Для управления нажмите на значок Umbra в трее.",ToolTipIcon.None);
            }
        }
        public void Expand(){
            if(Full)return;
            var display=Screen.FromControl(Gallery);
            var view=new FullWindow(display,Logo);
            expanded=view;
            view.FormClosed+=(s,e)=>{
                expanded=null;
                Engine.SetBig(IntPtr.Zero,null);
                if(!closing){Gallery.Activate();Gallery.Invalidate();}
            };
            try{
                Engine.DropPreview();view.Show(Gallery);
                Engine.SetBig(view.Handle,display);
                Engine.Refresh();Engine.Tick(Rectangle.Empty,false,display);
                view.Activate();
            }catch{view.Close();throw;}
        }
        public void Guard(Action fn){
            if(closing)return;
            try{fn();}
            catch(Exception e){Problem(e);}
        }
        void ThreadError(object sender,ThreadExceptionEventArgs args){Problem(args.Exception);}
        void Problem(Exception e) {
            if(tests)throw e;
            if(showingError||closing)return;
            showingError=true;
            try{
                if(Gallery.CanPaint)MessageBox.Show(Gallery,e.Message,"Umbra",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                else tray?.ShowBalloonTip(4000,"Umbra",e.Message,ToolTipIcon.Warning);
            }finally{showingError=false;}
        }
        public void Changed(bool reattach=false){
            if(reattach&&Config.Active>=0)Engine.Attach();
            Engine.Refresh();
            Gallery.Invalidate();
            UpdateTray();
            if(tests)return;
            try{Config.Save();}catch(Exception e){if(!warnedAboutSave){warnedAboutSave=true;Problem(e);}}
        }
        public void ResetPeriod(){
            int minutes=Options.Periods[Config.Period];
            cycleAt=minutes==0?double.PositiveInfinity:Engine.Now+minutes*60;
        }
        public void Apply(int index,string file=""){
            string last=Config.WallpaperFile;
            Config.WallpaperFile=file;
            int old=Config.Active;
            bool paused=Config.Pause;
            Config.Active=index;Config.Pause=false;
            try{
                if(last!=file||Engine.Walls.Count==0||Engine.Walls.Any(w=>!w.Attached))Engine.Attach();
            }catch{Config.WallpaperFile=last;Config.Active=old;Config.Pause=paused;throw;}
            ResetPeriod();Changed();failures=0;retryAt=0;
        }
        public void Switch(int index,bool follow){
            Apply(index);
            if(follow){Config.PreviewFile="";Config.Current=index;Gallery.FollowScene();Gallery.PreviewPaused=false;Engine.DropPreview();Changed();}
        }
        public void Pause(){
            if(Config.Active<0)return;
            Config.Pause=!Config.Pause;
            if(!Config.Pause)ResetPeriod();
            Changed();
        }
        public void Remove(){
            Engine.Unmount();Engine.Live.Clear();SyncPeople();
            Config.Pause=false;Config.Active=-1;Config.WallpaperFile="";
            retryAt=0;failures=0;
            ResetPeriod();Changed();
        }
        public void Quit(){
            closing=true;
            if(Full)expanded.Close();
            Gallery.Quit();
            if(!tests)Application.ExitThread();
        }
        void CreateTray(){
            menu=new ContextMenuStrip {ShowImageMargin=false,ShowCheckMargin=true};
            menu.Items.Add("Открыть Umbra",null,(s,e)=>Guard(ShowWindow));
            play=new ToolStripMenuItem("Пауза",null,(s,e)=>Guard(Pause));
            next=new ToolStripMenuItem("Следующие обои",null,(s,e)=>Guard(()=>Switch(Config.Next(1,true),true)));
            remove=new ToolStripMenuItem("Снять обои",null,(s,e)=>Guard(Remove));
            scenes=new ToolStripMenuItem("Выбрать обои");
            for(int i=0;i<Scene.Library.Length;i++){
                int k=i;
                scenes.DropDownItems.Add(Scene.Library[k].Title,null,(s,e)=>Guard(()=>Switch(k,true)));
            }
            menu.Items.AddRange(new ToolStripItem[]{new ToolStripSeparator(),play,next,scenes,remove,new ToolStripSeparator()});
            menu.Items.Add("Выход",null,(s,e)=>Quit());
            tray=new NotifyIcon{Icon=Logo,Visible=true,ContextMenuStrip=menu,Text="Umbra"};
            tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Guard(ShowWindow);};
            UpdateTray();
        }
        void UpdateTray(){
            if(tray==null)return;
            play.Enabled=remove.Enabled=Config.Active>=0;
            play.Text=Config.Pause?"Продолжить":"Пауза";
            for(int i=0;i<scenes.DropDownItems.Count;i++)((ToolStripMenuItem)scenes.DropDownItems[i]).Checked=i==Config.Active&&Config.WallpaperFile=="";
            tray.Text=Config.Active<0?"Umbra":("Umbra • "+(Config.WallpaperFile==""?Scene.Library[Config.Active].Title:"Мои обои")+(Engine.DesktopPaused?" • Пауза":""));
        }
        void ScheduleRetry(Exception e){
            if(Config.WallpaperFile!=""&&e is MovieError){
                Remove();Problem(e);return;
            }
            Engine.Unmount();
            failures++;
            retryAt=Engine.Now+Math.Min(30,Math.Pow(2,Math.Min(5,failures)));
            if(failures==3)Problem(e);
        }
        public void OnArrival(Contact c){
            var signal=new Cue(c.Kind,Friends.Private?"Друг":c.Name,Engine.Now,false,c.Key);
            if(Config.Active>=0)Engine.Live.Put(signal);
            if(Gallery.ShowPreview||Full)Engine.Sample.Put(signal);
        }
        public void SyncPeople(bool clear=false){
            var icons=Friends.Enabled&&Friends.WhileOnline?Friends.People.Where(c=>c.Last.Online)
                .Select(c=>new Cue(c.Kind,Friends.Private?"Друг":c.Name,Engine.Now,false,c.Key)).ToArray():Array.Empty<Cue>();
            if(clear){Engine.Live.Clear();Engine.Sample.Clear();}
            else foreach(var person in Friends.People)if(person.Last.State==Presence.Offline){
                // A background arrival can be queued during auto-pause; a confirmed
                // sign-out before the desktop becomes visible cancels that arrival.
                Engine.Live.Forget(person.Key);Engine.Sample.Forget(person.Key);
            }
            Engine.Live.SetAmbient(icons);
            Engine.Sample.SetAmbient(icons);
            Engine.Refresh();
        }
        void Tick(object sender,EventArgs args){
            if(!ready||inTick||closing||showingError)return;
            inTick=true;
            try{
                var now=Engine.Now;
                if(now>=updateAt){
                    updateAt=now+.34;
                    if(request!=null&&request.WaitOne(0))ShowWindow();
                    if(!Engine.Locked&&Friends.Tick(now,OnArrival)){
                        SyncPeople();Gallery.Invalidate();
                    }
                    if(Engine.Icons.Latest.Points.Length!=previousCount||wasPaused!=Engine.DesktopPaused){
                        previousCount=Engine.Icons.Latest.Points.Length;wasPaused=Engine.DesktopPaused;
                        Gallery.Invalidate();UpdateTray();
                    }
                }
                if(relayoutAt!=0&&now>=relayoutAt){
                    relayoutAt=0;
                    if(Full)expanded.Close();
                    Gallery.Reposition();
                    Engine.ClearDisplays();
                    if(Config.Active>=0)Engine.Attach();
                    Engine.Refresh();
                }
                if(retryAt!=0){
                    if(now<retryAt){timer.Interval=160;return;}
                    retryAt=0;
                    if(Full)expanded.Close();
                    Engine.ResetDevice();
                    Engine.Refresh();
                }
                if(Config.WallpaperFile==""&&now>=cycleAt&&Config.Active>=0&&!Engine.DesktopPaused){
                    bool follow=Config.Active==Config.Current&&!Gallery.CanPaint;
                    Switch(Config.Next(1,true),follow);
                }
                bool show=Gallery.ShowPreview;
                var rect=show?Gallery.PreviewScreenRect:Rectangle.Empty;
                if(show && now>=nextPreviewCheck) {
                    bool covered=DesktopLayer.Covered(rect,Gallery.Handle);
                    if(previewCovered&&!covered)Engine.Refresh();
                    previewCovered=covered;nextPreviewCheck=now+.59;
                }
                bool live=show&&!previewCovered&&!Gallery.PreviewPaused||Full;
                bool changed=Engine.Tick(rect,(Gallery.PreviewPaused||previewCovered)&&!Full,
                    show?Screen.FromControl(Gallery):Screen.PrimaryScreen);
                if(changed&&!Full)Gallery.RenderChanged();
                if(failures>0&&Engine.Walls.Count>0)failures=0;
                int interval=Engine.Locked||(!live&&(Engine.Walls.Count==0||Engine.DesktopPaused))?170:10;
                if(timer.Interval!=interval)timer.Interval=interval;
            }catch(Exception e){ScheduleRetry(e);}
            finally{inTick=false;}
        }
        void Queue(Action a){
            if(disposed||closing||!Gallery.IsHandleCreated)return;
            try{Gallery.BeginInvoke(a);}catch(InvalidOperationException){}
        }
        void DisplayChanged(object sender,EventArgs e)=>Queue(()=>relayoutAt=Engine.Now+.72);
        void Switched(object sender,SessionSwitchEventArgs e)=>Queue(()=>{
            if(e.Reason==SessionSwitchReason.SessionLock||e.Reason==SessionSwitchReason.ConsoleDisconnect)Engine.Locked=true;
            if(e.Reason==SessionSwitchReason.SessionUnlock||e.Reason==SessionSwitchReason.ConsoleConnect){ Engine.Locked=false;Engine.Refresh();}
        });
        void PowerChanged(object sender,PowerModeChangedEventArgs e)=>Queue(()=>{
            if(e.Mode==PowerModes.Suspend)Engine.Locked=true;
            if(e.Mode==PowerModes.Resume){Engine.Locked=false;Engine.Refresh();relayoutAt=Engine.Now+1.3;}
            if(e.Mode==PowerModes.StatusChange)Engine.Refresh();
        });
        public void Dispose(){
            if(disposed)return;disposed=true;closing=true;
            if(!tests){
                SystemEvents.DisplaySettingsChanged-=DisplayChanged;
                SystemEvents.SessionSwitch-=Switched;
                SystemEvents.PowerModeChanged-=PowerChanged;
                Application.ThreadException-=ThreadError;
            }
            timer.Stop();timer.Dispose();
            if(Full)expanded.Close();
            if(tray!=null){tray.Visible=false;tray.Dispose();}
            menu?.Dispose();Friends.Dispose();Engine.Dispose();Gallery.Dispose();Logo.Dispose();
        }
    }
}
