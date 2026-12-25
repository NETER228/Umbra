#if DIAGNOSTICS
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;

namespace Umbra
{
    internal static partial class Program
    {
        static int CheckSocial(string[] args){
            string folder=args[1];
            var prior=Options.Folder;
            Options.Folder=Path.Combine(folder,"Social_"+Guid.NewGuid().ToString("N"));
            try {
                var steam=new Contact(Service.Steam,"https://steamcommunity.com/profiles/76561197960435530/?l=russian","","Стример");
                var dc=new Contact(Service.Discord,"https://discord.com/channels/81384788765712384/1234567890","Тест","");
                Assert(dc.Account=="81384788765712384"&&steam.Endpoint=="https://steamcommunity.com/profiles/76561197960435530/?xml=1","account URL");
                var vanity=new Contact(Service.Steam,"https://steamcommunity.com/id/Test_A/","","");
                Assert(vanity.Account=="id/test_a","Steam vanity");
                foreach(var val in new[]{"","https://example.com/","../", "https://steamcommunity.com.evil/id/abc","id/abc/..","test\nabc","data:text/plain,foo","00000000000000000"}){
                    foreach(var kind in new[]{Service.Steam,Service.Discord}){
                        bool failed=false;
                        try{new Contact(kind,val,"foo","");}catch(FormatException){failed=true;}
                        Assert(failed,"Unsafe or malformed endpoint");
                    }
                }
                Observation Parse(string status,string privacy)=>PublicProfiles.Steam(Encoding.UTF8.GetBytes(
                    "<profile><steamID64>76561197960435530</steamID64><steamID><![CDATA[Лис & Луна]]></steamID>"+
                    "<onlineState>"+status+"</onlineState><privacyState>"+privacy+"</privacyState><visibilityState>3</visibilityState></profile>"),steam.Account);
                Assert(Parse("in-game","public").State==Presence.Playing&&Parse("offline","private").State==Presence.Unknown,"Steam privacy/game");
                var yes=Parse("online","public");var no=Parse("offline","public");
                Assert(yes.Name=="Лис & Луна"&&yes.Online&&!no.Online,"Steam parse");
                Observation Widget(string members,int count=1)=>PublicProfiles.Discord(Encoding.UTF8.GetBytes(
                    "{\"id\":\"81384788765712384\",\"presence_count\":"+count+",\"members\":["+members+"]}"),new[]{dc}).Values[0];
                string one="{\"username\":\"Тест\",\"status\":\"idle\"}";
                Assert(Widget(one).State==Presence.Away&&Widget(one+","+one,2).State==Presence.Unknown&&Widget("",0).State==Presence.Offline&&Widget("",101).State==Presence.Unknown,"Discord visibility/identity");
                Assert(!steam.Observe(yes,0)&&!steam.Observe(no,75)&&!steam.Observe(yes,150),"first sync, debounce");
                Assert(!steam.Observe(no,225)&&!steam.Observe(no,300)&&steam.Observe(yes,375),"reconnect");
                Assert(!steam.Observe(Observation.Missing("error"),450)&&!steam.Observe(yes,525),"network");
                Assert(!steam.Observe(no,600)&&!steam.Observe(no,675)&&!steam.Observe(yes,999),"sleep");
                string dummy=new string('a',32);
                Assert(PublicProfiles.IsKey(dummy)&&!PublicProfiles.IsKey("not a token"),"key format");
                using(var req=PublicProfiles.SummariesRequest(new[]{steam},dummy)){
                    Assert(req.Headers.Contains("x-webapi-key")&&req.RequestUri.Host=="api.steampowered.com"&&!req.RequestUri.ToString().Contains(dummy),"API host and header");
                }
                var api=PublicProfiles.Summaries(Encoding.UTF8.GetBytes("{\"response\":{\"players\":[{\"steamid\":\"76561197960435530\",\"personastate\":1,\"communityvisibilitystate\":3,\"personaname\":\"Test\",\"gameid\":\"500\"}]}}"),new[]{steam});
                Assert(api.Values[0].State==Presence.Playing,"summaries");
                using(var contacts=new Roster()){
                    contacts.SetSteamKey(dummy);
                    contacts.Change(null,steam);contacts.Change(null,dc);contacts.Change(null,vanity);
                    contacts.Toggle(true);contacts.ToggleWhileOnline();contacts.Toggle(false);
                    var store=Encoding.UTF8.GetString(File.ReadAllBytes(contacts.FilePath));
                    Assert(!store.Contains(dummy)&&!store.Contains(dc.Account)&&!store.Contains(steam.Alias),"DPAPI");
                }
                using(var contacts=new Roster()){
                    Assert(contacts.HasSteamKey&&!contacts.Enabled&&contacts.WhileOnline&&contacts.Private&&contacts.People.Count==3&&contacts.People.Last().Name==steam.Name&&contacts.People[1].Key==dc.Key,"contacts round trip");
                    contacts.Change(contacts.People[1],null);
                    Assert(contacts.People.Count==2,"delete contact");
                }
                var queue=new Announcer();
                queue.Put(new Cue(Service.Steam,"first",0,false,"1"));
                queue.Put(new Cue(Service.Steam,"first",0,false,"1"));
                queue.Put(new Cue(Service.Discord,"second",0,false,"2"));
                queue.Tick(50,1,false);Assert(queue.Current==null,"hidden");
                queue.Tick(51,1,true);Assert(queue.Current.Name=="first","arrival");
                queue.Tick(66,15,true);Assert(queue.Current.Name=="second","deduplication");
                queue.Tick(67,1,false);Assert(queue.Age==0,"freeze");
                queue.Tick(220,1,true);Assert(queue.Current==null,"expire");
                queue.Put(new Cue(Service.Steam,"left",221,false,"a"));
                queue.Put(new Cue(Service.Discord,"stayed",222,false,"b"));
                queue.Put(new Cue(Service.Steam,"also left",223,false,"c"));
                queue.Tick(223,0,false);queue.Forget("a");queue.Forget("c");
                queue.Tick(224,1,true);Assert(queue.Shown?.Key=="b","skip sign-outs during pause and keep order");
                queue.Forget("b");queue.Tick(225,1,true);
                Assert(queue.Shown==null,"remove current after confirmed departure");
                Console.WriteLine("OK: public profile validation, status parsing, privacy, reconnect, encrypted storage, optional Web API header/response and FIFO");
                if(args.Contains("public")){
                    var a=PublicProfiles.Read(new[]{steam},CancellationToken.None);
                    var b=PublicProfiles.Read(new[]{dc},CancellationToken.None);
                    Task.WaitAll(a,b);
                    Console.WriteLine("Steam public sample: "+a.Result.Values[0].State+" "+a.Result.Values[0].Info);
                    Console.WriteLine("Discord public guild: "+b.Result.Suggestions.Length+" distinct names; no names logged. "+b.Result.Values[0].Info);
                    Assert(a.Result.Values[0].State!=Presence.Unknown&&b.Result.Suggestions.Length>0,"Live integration");
                }
            }finally{
                if(File.Exists(Path.Combine(Options.Folder,"contacts.dat")))File.Delete(Path.Combine(Options.Folder,"contacts.dat"));
                if(Directory.Exists(Options.Folder))Directory.Delete(Options.Folder);
                Options.Folder=prior;
            }
            return 0;
        }
    }
}
#endif
