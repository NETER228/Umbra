using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Umbra
{
    internal sealed class Cue
    {
        public const double Duration=13;
        public readonly Service Kind;
        public readonly string Name,Key;
        public readonly bool Demo;
        public readonly double Time;
        public Cue(Service service,string label,double seconds,bool demo=false,string key=""){
            Kind=service;Name=label;Time=seconds;Demo=demo;Key=key;
        }
        public string Subtext=>(Kind==Service.Steam?"STEAM":"DISCORD")+(Demo?"    /    ТЕСТ":"    /    В СЕТИ");
    }

    // Queue on the GUI thread. Ignore stale signals, freeze when the surface cannot be seen.
    internal sealed class Announcer
    {
        readonly Queue<Cue> queue=new Queue<Cue>();
        public Cue Current {get;private set;}
        public double Age {get;private set;}
        Cue[] ambient=Array.Empty<Cue>();
        int page;
        double duration;
        public Cue Shown=>Current??(ambient.Length==0?null:ambient[page]);
        public float ShownAge {
            get {
                if(Current!=null)return (float)Age;
                if(duration<2.0)return (float)duration;
                if(ambient.Length>1&&duration>18.0)return (float)(Cue.Duration-20.0+duration);
                return ambient.Length>1?(float)(2.0+(duration-2.0)*.5625):(float)(5.8-3.8*Math.Cos((duration-2.0)*.31));
            }
        }
        public void SetAmbient(Cue[] list){
            if(ambient.Length==list.Length&&ambient.Select((c,i)=>c.Key==list[i].Key&&c.Name==list[i].Name).All(ok=>ok))return;
            ambient=list;page=0;duration=0;
        }
        public void Clear(){queue.Clear();Current=null;Age=0;SetAmbient(Array.Empty<Cue>());}
        public void Forget(string key){
            if(Current!=null&&!Current.Demo&&Current.Key==key){Current=null;Age=0;}
            int count=queue.Count;
            for(int i=0;i<count;i++){
                var item=queue.Dequeue();
                if(item.Key!=key)queue.Enqueue(item);
            }
        }
        public void Put(Cue cue){
            if(cue.Demo){Current=cue;Age=0;return;}
            if((Current?.Key==cue.Key&&!Current.Demo)||queue.Any(x=>x.Key==cue.Key))return;
            if(queue.Count>=8)queue.Dequeue();
            queue.Enqueue(cue);
        }
        public void Tick(double now,double dt,bool canPlay) {
            if(Current!=null){
                if(now-Current.Time>180)Current=null;
                else if(canPlay){Age+=dt;if(Age>=Cue.Duration)Current=null;}
            }
            if(!canPlay)return;
            if(Current==null&&ambient.Length>0){
                duration+=dt;
                if(duration>=20.0&&ambient.Length>1){page=(page+1)%ambient.Length;duration=0;}
            }
            while(Current==null&&queue.Count>0){
                var c=queue.Dequeue();
                if(now-c.Time<=180){Current=c;Age=0;}
            }
        }
    }

    internal sealed class Roster:IDisposable
    {
        public const int Limit=24;
        public readonly List<Contact> People=new List<Contact>();
        public bool Enabled=true,Private,WhileOnline;
        string steamKey="";
        public bool HasSteamKey=>steamKey.Length!=0;
        public void SetSteamKey(string value){
            if(value!=""&&!PublicProfiles.IsKey(value))throw new FormatException("Нужны 32 символа ключа Steam Web API.");
            steamKey=value;
            if(targets?.Any(c=>c.NumericSteam)==true)Cancel();
            foreach(var p in People.Where(c=>c.NumericSteam)){p.Reset();due.Remove(p.Endpoint);}
            Persist();
        }
        public int Online=>Enabled?People.Count(x=>x.Last.Online):0;
        public string Error="";
        public string FilePath=>Path.Combine(Options.Folder,"contacts.dat");
        readonly bool tests;
        readonly Dictionary<string,double> due=new Dictionary<string,double>();
        readonly Dictionary<string,string[]> choices=new Dictionary<string,string[]>();
        readonly Dictionary<string,double> refreshed=new Dictionary<string,double>();
        readonly Dictionary<Service,double> slow=new Dictionary<Service,double>();
        readonly CancellationTokenSource life=new CancellationTokenSource();
        CancellationTokenSource pending;
        Task<PublicProfiles.Batch> work;
        Contact[] targets;
        double next;
        public Roster(bool testing=false) {
            tests=testing;
            if(!tests)Load();
        }
        public string[] Names(string account)=>choices.TryGetValue(account,out var v)?v:Array.Empty<string>();
        double nextFind;
        public async Task<string> Discover(Contact server,double now){
            if(tests||!Enabled)return "Сначала включите проверку статусов.";
            if(refreshed.TryGetValue(server.Account,out var last)&&now-last<45&&Names(server.Account).Length>0)return "";
            if(now<nextFind || (slow.TryGetValue(Service.Discord,out var wait)&&now<wait))
                return "Повторите запрос немного позже.";
            nextFind=now+15;
            var result=await PublicProfiles.Read(new[]{server},life.Token);
            if(!Enabled||life.IsCancellationRequested)return "";
            if(result.Values[0].Info=="Лимит запросов")slow[Service.Discord]=now+result.Delay;
            refreshed[server.Account]=now;
            choices[server.Account]=result.Suggestions;
            if(result.Suggestions.Length==0)return result.Values[0].Info==""?"В виджете сейчас нет участников.":result.Values[0].Info;
            return "";
        }
        // Local per-user DPAPI. No status history is serialized.
        public void Save(){
            if(tests)return;
            Directory.CreateDirectory(Options.Folder);
            byte[] data;
            using(var buf=new MemoryStream()){
                using(var writer=new BinaryWriter(buf,Encoding.UTF8,true)){
                    writer.Write(3);writer.Write(Enabled);writer.Write(Private);writer.Write(WhileOnline);writer.Write(steamKey);writer.Write(People.Count);
                    foreach(var c in People){
                        writer.Write((int)c.Kind);writer.Write(c.Account);writer.Write(c.Nick);writer.Write(c.Alias);
                    }
                }
                data=ProtectedData.Protect(buf.ToArray(),null,DataProtectionScope.CurrentUser);
            }
            var tmp=FilePath+".tmp";
            File.WriteAllBytes(tmp,data);
            if(File.Exists(FilePath))File.Replace(tmp,FilePath,null);else File.Move(tmp,FilePath);
            Error="";
        }
        void Load(){
            if(!File.Exists(FilePath))return;
            try {
                if(new FileInfo(FilePath).Length>65536)throw new IOException();
                var bytes=ProtectedData.Unprotect(File.ReadAllBytes(FilePath),null,DataProtectionScope.CurrentUser);
                using(var reader=new BinaryReader(new MemoryStream(bytes))){
                    int version=reader.ReadInt32();
                    if(version<1||version>3)throw new InvalidDataException();
                    Enabled=reader.ReadBoolean();Private=reader.ReadBoolean();
                    WhileOnline=version>1&&reader.ReadBoolean();
                    if(version>2)steamKey=reader.ReadString();
                    if(steamKey!=""&&!PublicProfiles.IsKey(steamKey))throw new InvalidDataException();
                    int count=reader.ReadInt32();
                    if(count<0||count>Limit)throw new InvalidDataException();
                    for(int i=0;i<count;i++){
                        var kind=reader.ReadInt32();
                        if(kind!=0&&kind!=1)throw new InvalidDataException();
                        People.Add(new Contact((Service)kind,reader.ReadString(),reader.ReadString(),reader.ReadString()));
                    }
                }
            }catch{People.Clear();steamKey="";Enabled=false;Error="Не удалось открыть список друзей в этом профиле Windows.";}
        }
        void Persist(){
            try {Save();}catch {Error="Не удалось сохранить список. Изменения действуют до выхода.";}
        }
        public void Change(Contact prior,Contact entry){
            if(entry!=null){
                if(prior==null&&People.Count>=Limit)throw new FormatException("Можно добавить до "+Limit+" друзей.");
                if(People.Any(p=>p!=prior&&p.Key==entry.Key))throw new FormatException("Этот контакт уже есть в списке.");
            }
            int i=prior==null?-1:People.IndexOf(prior);
            if(i>=0)People.RemoveAt(i);
            if(entry!=null)People.Insert(i>=0?i:0,entry);
            if(prior!=null&&!People.Any(p=>p.Endpoint==prior.Endpoint)){
                if(targets?.Contains(prior)==true)Cancel();
                choices.Remove(prior.Account);refreshed.Remove(prior.Account);
                due.Remove(prior.Endpoint);
            }
            if(entry!=null && (!due.ContainsKey(entry.Endpoint)||prior?.Endpoint!=entry.Endpoint))
                due[entry.Endpoint]=0;
            Persist();
        }
        public void ToggleWhileOnline(){WhileOnline=!WhileOnline;Persist();}
        public void Toggle(bool hide){
            if(hide)Private=!Private;
            else{
                Enabled=!Enabled;
                if(!Enabled){Cancel();choices.Clear();refreshed.Clear();}
                foreach(var c in People)c.Reset();
                due.Clear();
            }
            Persist();
        }
        void Cancel(){
            if(pending!=null){pending.Cancel();pending.Dispose();pending=null;}
            targets=null;work=null;
        }
        public bool Tick(double now,Action<Contact> arrival){
            if(tests||!Enabled||People.Count==0)return false;
            bool change=false;
            if(work!=null){
                if(!work.IsCompleted)return false;
                var group=targets;
                var first=group[0];
                var result=work.Status==TaskStatus.RanToCompletion?work.Result:
                    new PublicProfiles.Batch(group.Length,"Ошибка сети",90);
                pending.Dispose();pending=null;work=null;targets=null;
                foreach(var c in group)due[c.Endpoint]=now+result.Delay;
                if(result.Values[0].Info=="Лимит запросов")slow[first.Kind]=now+result.Delay;
                else if(first.Kind==Service.Steam)slow[Service.Steam]=now+6;
                if(first.Kind==Service.Discord){choices[first.Account]=result.Suggestions;refreshed[first.Account]=now;}
                for(int i=0;i<group.Length;i++){
                    var person=group[i];
                    if(!People.Contains(person))continue;
                    if(person.Observe(result.Values[i],now))arrival(person);
                    change=true;
                }
            }
            if(now<next)return change;
            next=now+1.6;
            // Group people on the same guild into one request. No work on the render thread.
            var ready=People.Where(c=>(!due.TryGetValue(c.Endpoint,out var t)||now>=t)&&
                (!slow.TryGetValue(c.Kind,out var wait)||now>=wait)).OrderBy(c=>due.TryGetValue(c.Endpoint,out var t)?t:0).FirstOrDefault();
            if(ready!=null){
                bool batch=ready.NumericSteam&&HasSteamKey;
                string key=batch?steamKey:"";
                var group=People.Where(c=>batch?c.NumericSteam:c.Endpoint==ready.Endpoint).ToArray();
                targets=group;pending=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
                var token=pending.Token;
                work=Task.Run(()=>PublicProfiles.Read(group,token,key));
            }
            return change;
        }
        public void Dispose(){Cancel();life.Cancel();life.Dispose();}
    }
}
