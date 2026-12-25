#if DIAGNOSTICS
using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Umbra
{
    internal sealed partial class Gallery
    {
        public void TestKeyEntry(string s){keyInput.Text=s;}
        public void TestEntry(string profileText,string name,string shownAs){
            profile.Text=profileText;nickname.Text=name;alias.Text=shownAs;
        }
    }
    internal static partial class Program
    {
        static int CheckFeatures(string[] args){
            var dir=args[1];
            Assert(Scene.Arrivals.Length==Scene.Library.Length,"one response per wallpaper");
            float normal=Painter.CueX(0,16f/9,null,.08f);
            var busy=new[]{new PointF(normal,.23f),new PointF(.31f,.23f)};
            Assert(normal>.51f&&Painter.CueX(0,16f/9,busy,.08f)<0,"use the free side for comet");
            Assert(Painter.CueX(5,16f/9,busy,.08f)==-normal,"preserve the ink composition");
            Assert(Painter.CueX(6,9f/16,null,.08f)==0,"keep orbit name on a vertical screen");
            using(var app=new Studio(new Options(),null,true,1.0f)){
                var g=app.Gallery;
                app.EnsureImages();
                g.TestClick("filter5");g.TestClick("wall10");g.TestClick("effects");
                g.TestClick("fx2");g.TestClick("fx4");g.TestClick("fx9");g.TestClick("intensity0");
                var look=app.Config.Looks[10];
                Assert(look.Stack==266&&look.Strength==1,"three simultaneous effects");
                g.TestClick("fx9");Assert(look.Stack==10,"remove one");
                app.Engine.Tick(g.PreviewRect,false,Screen.PrimaryScreen);
                g.Snapshot(Path.Combine(dir,"Stack.png"));
                g.TestClick("fx0");g.TestClick("closeFx");
                Assert(look.Stack==0,"reset");
                g.TestClick("filter6");g.TestClick("wall19");g.TestClick("try");
                Assert(app.Engine.Sample.Current.Demo&&app.Engine.Live.Current==null,"preview demo does not leak to desktop");
                g.TestClick("page2");
                Assert(g.FriendsPage&&!g.Settings&&!g.ShowPreview,"contacts page");
                g.TestClick("api");
                g.Snapshot(Path.Combine(dir,"API.png"));
                g.TestKeyEntry("00");g.TestClick("saveKey");Assert(!app.Friends.HasSteamKey,"reject key");
                g.TestKeyEntry(new string('f',32));g.TestClick("saveKey");Assert(app.Friends.HasSteamKey,"store key");
                g.TestClick("api");g.TestClick("clearKey");g.TestClick("clearKey");Assert(!app.Friends.HasSteamKey,"remove key");
                g.TestEntry("invalid","","");g.TestClick("saveFriend");
                Assert(app.Friends.People.Count==0,"malformed identifier");
                g.TestEntry("76561197960435530","","Александр");g.TestClick("saveFriend");
                var a=app.Friends.People.Single();
                g.TestClick("service1");
                g.TestEntry("81384788765712384","user-one","Соня");g.TestClick("saveFriend");
                var b=app.Friends.People.First();
                Assert(app.Friends.People.Count==2&&a.Name=="Александр"&&b.Name=="Соня","contact add");
                g.TestEntry("81384788765712384","user-one","Эй");g.TestClick("saveFriend");
                Assert(app.Friends.People.Count==2,"no duplicate");
                g.TestClick("addFriend");
                a.Observe(new Observation(Presence.Here),1);
                b.Observe(new Observation(Presence.Away),1);
                g.TestClick("stay");
                Assert(app.Engine.Live.Shown.Name=="Соня","ongoing appearance");
                app.Engine.Live.Tick(22,21,true);
                Assert(app.Engine.Live.Shown.Name=="Александр","rotation");
                g.TestClick("privacy");
                Assert(app.Engine.Live.Shown.Name=="Друг","hidden label");
                g.TestClick("privacy");
                g.TestClick("contact0");
                g.Snapshot(Path.Combine(dir,"Roster.png"));
                g.TestEntry("81384788765712384","user-one","Волна");g.TestClick("saveFriend");
                Assert(app.Friends.People[0].Name=="Волна","edit");
                g.TestClick("personDemo0");
                Assert(!g.FriendsPage&&app.Engine.Sample.Shown.Name=="Волна"&&app.Engine.Sample.Shown.Kind==Service.Discord,"per-contact preview");
                app.Engine.Sample.Tick(4,4,true);
                app.Engine.Tick(g.PreviewRect,false,Screen.PrimaryScreen);
                g.Snapshot(Path.Combine(dir,"LoftGallery.png"));
                g.TestClick("page2");g.TestClick("contact0");g.TestClick("delete");g.TestClick("delete");
                Assert(app.Friends.People.Count==1,"remove");
                g.TestClick("watch");
                Assert(!app.Friends.Enabled&&app.Engine.Live.Shown==null&&app.Engine.Sample.Shown==null,"disconnect");
                g.TestClick("page0");g.TestClick("filter0");
                g.TestKey(Keys.PageDown);g.TestClick("wall0");g.TestKey(Keys.PageUp);g.TestClick("wall16");
                Console.WriteLine("OK: pages, filters, contacts, privacy, rotation, edit/delete, preview isolation and effect stack");
                var painter=app.Engine.Painter;
                using(var outp=painter.Gpu.Target(640,360,IntPtr.Zero)){
                    var state=new Motion(16f/9f);
                    for(int i=0;i<42;i++)state.Advance("Horizon",1.0/30,5.0+i/30.0,16f/9f,new PointF(-.5f+.026f*i,.16f),null);
                    var p=state.Values;p[197]=1;
                    var cue=new Cue(Service.Discord,"Привет • こんにちは • Люминесценция",1);
                    byte[] Pixels(string id,int stack=0,Cue e=null,float age=0,string png=null){
                        p[209]=stack;
                        painter.Draw(outp,id,p,null,e,age);
                        using(var image=painter.Gpu.Snapshot(outp)){
                            if(png!=null)image.Save(Path.Combine(dir,png+".png"),ImageFormat.Png);
                            return PixelArray(image);
                        }
                    }
                    var src=Pixels("Horizon");
                    for(int i=1;i<Scene.Effects.Length;i++){
                        var delta=Delta(src,Pixels("Horizon",1<<(i-1),null,0,"fx"+i));
                        Console.WriteLine("effect "+i+": "+delta.ToString("F4"));
                        Assert(delta>.001,"missing overlay "+Scene.Effects[i]);
                    }
                    var combos=Pixels("Horizon",10,null,0,"fxStack");
                    Assert(Delta(combos,Pixels("Horizon",2))>.01&&Delta(combos,Pixels("Horizon",8))>.01,"independent layers");
                    Assert(Delta(src,Pixels("Horizon"))<.001,"state restored after passes");
                    foreach(var item in Scene.Library){
                        src=Pixels(item.Id);
                        byte[] active=Pixels(item.Id,0,cue,4,"online_"+item.Id);
                        byte[] end=Pixels(item.Id,0,cue,13);
                        double difference=Delta(src,active),fade=Delta(src,end);
                        Console.WriteLine("signal "+item.Id+" "+difference.ToString("F3")+" fade "+fade.ToString("F3"));
                        Assert(difference>.02&&fade<.04,"notice "+item.Id);
                    }
                }
            }
            Console.WriteLine("FEATURES PASS");return 0;
        }
    }
}
#endif
