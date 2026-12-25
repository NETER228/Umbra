using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static Umbra.Theme;

namespace Umbra
{
    internal sealed partial class Gallery
    {
        bool localPage;
        bool HasFile=>cfg.PreviewFile!="";
        void EnableFiles(){
            AllowDrop=true;
            DragEnter+=(s,e)=>{
                var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(paths?.Length==1&&Movie.Supported(paths[0]))e.Effect=DragDropEffects.Copy;
            };
            DragDrop+=(s,e)=>{
                var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(paths?.Length==1)studio.Guard(()=>ChooseFile(paths[0]));
            };
        }
        void Browse(){
            using(var dlg=new OpenFileDialog{
                Title="Выберите свои обои",RestoreDirectory=true,
                Filter="Видео и анимация|*.mp4;*.m4v;*.webm;*.mov;*.mkv;*.avi;*.gif"
            })if(dlg.ShowDialog(this)==DialogResult.OK)ChooseFile(dlg.FileName);
        }
        internal void ChooseFile(string path){
            engine.OpenPreview(path,PreviewRect.Width,PreviewRect.Height);
            cfg.PreviewFile="";ChangePage(false);
            localPage=true;cfg.PreviewFile=path;PreviewPaused=false;
            cfg.Recent.RemoveAll(f=>string.Equals(f,path,StringComparison.OrdinalIgnoreCase));
            cfg.Recent.Insert(0,path);
            if(cfg.Recent.Count>10)cfg.Recent.RemoveAt(10);
            studio.Changed();
        }
        void LocalPage(){
            string active=cfg.WallpaperFile;
            if(active!=""){ChooseFile(active);return;}
            ChangePage(false);engine.DropPreview();localPage=true;Invalidate();
        }
        void LocalBody(Canvas c){
            const int x=674;
            bool playing=HasFile&&cfg.PreviewFile==cfg.WallpaperFile;
            c.Label("ЛОКАЛЬНЫЙ ФАЙЛ",new RectangleF(x,86,398,27),12,Accent,2);
            c.Label(HasFile?Path.GetFileNameWithoutExtension(cfg.PreviewFile):"Своя анимация",
                new RectangleF(x,117,398,50),28,Theme.Text,2);
            c.Label("Видео или GIF повторяется без звука. Курсор, значки и события друзей на него не влияют.",
                new RectangleF(x,169,398,68),15,Sub,0,0,true);
            var pick=new RectangleF(x,245,398,46);
            c.Box(pick,Hot("browse")?Soft:Card,12);
            c.Label(HasFile?"Выбрать другой файл":"Выбрать файл",pick,16,Theme.Text,1,1);
            Target("browse",pick,Browse,"Ctrl + O");
            c.Label("Файл остаётся на диске. При переносе выберите его заново.",new RectangleF(x,303,398,56),14,Sub,0,0,true);
            var apply=new RectangleF(x,373,398,53);
            if(HasFile){
                if(playing)c.Box(apply,Hot("apply")?Soft:Card,14);
                else c.Grad(apply,Hot("apply")?0xffbe87:0xffa668,0xff824e,14,255,255,false);
                Target("apply",apply,()=>{if(playing)studio.Remove();else studio.Apply(cfg.Current,cfg.PreviewFile);});
            }else c.Box(apply,Soft,14);
            c.Label(playing?"Снять обои":"Установить обои",apply,17,!HasFile?Dim:playing?Theme.Text:Dark,2,1);
            c.Edge(32,452,1072,452,Stroke);
            c.Label("Недавние файлы",new RectangleF(32,462,350,38),21,Theme.Text,2);
            if(cfg.Recent.Count==0)c.Label("Открытые видео и GIF появятся здесь",new RectangleF(32,548,1040,52),16,Sub,0,1);
            for(int i=0;i<cfg.Recent.Count;i++){
                string file=cfg.Recent[i],key="local"+i;
                var r=new RectangleF(32+526*(i%2),509+46*(i/2),514,40);
                c.Box(r,Hot(key)||cfg.PreviewFile==file?Soft:Card,10);
                c.Symbol("play",r.X+21,r.Y+20,15,file==cfg.WallpaperFile?0x75e7a6:Accent,true);
                c.Label(Path.GetFileName(file),new RectangleF(r.X+43,r.Y,449,40),14,Theme.Text,1);
                Target(key,r,()=>ChooseFile(file),file);
            }
            if(cfg.Recent.Count>0){
                var clear=new RectangleF(883,462,189,37);
                c.Label("Очистить список",clear,14,Hot("clearFiles")?Accent:Sub,1,2);
                Target("clearFiles",clear,()=>{cfg.Recent.Clear();studio.Changed();},"Файлы на диске сохранятся");
            }
        }
        void EmptyPreview(Canvas c,bool events){
            var box=PictureBox;
            c.Grad(box,0x292831,0x16171e,16);
            c.Stroke(box,Hot("drop")?Accent:Stroke,16);
            c.Dot(335,211,34,0xff985b,30);
            c.Symbol("play",336,211,28,Accent,true);
            c.Label("Перетащите видео или GIF",new RectangleF(32,258,606,38),21,Theme.Text,2,1);
            c.Label("MP4    MOV    WEBM    MKV    AVI    M4V    GIF",new RectangleF(32,301,606,24),13,Sub,1,1);
            if(events)Target("drop",box,Browse);
        }
    }
}
