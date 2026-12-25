using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace Umbra
{
    // Only public observations. No Steam client files, cookies, Discord tokens or IDs from widget results.
    internal enum Service { Steam, Discord }
    internal enum Presence { Unknown, Offline, Here, Playing, Away, Busy }
    internal sealed class Observation
    {
        public readonly Presence State;
        public readonly string Name,Info;
        public bool Online=>State>=Presence.Here;
        public Observation(Presence state,string name="",string info=""){State=state;Name=name;Info=info;}
        public static Observation Missing(string why)=>new Observation(Presence.Unknown,"",why);
        public string Description=>State==Presence.Unknown?Info:State==Presence.Offline?"Не в сети":
            State==Presence.Playing?"В игре":State==Presence.Busy?"Не беспокоить":State==Presence.Away?"Отошёл":"В сети";
    }
    internal sealed class Contact
    {
        public readonly Service Kind;
        public readonly string Account,Nick,Alias;
        public string Endpoint=>Kind==Service.Steam?"https://steamcommunity.com/"+Account+"/?xml=1":
            "https://discord.com/api/v10/guilds/"+Account+"/widget.json";
        public bool NumericSteam=>Kind==Service.Steam&&Account.StartsWith("profiles/",StringComparison.Ordinal);
        public string Input=>Kind==Service.Steam?"https://steamcommunity.com/"+Account:Account;
        public string Key=>Kind+"|"+Account+"|"+Nick;
        public string Fallback=>Kind==Service.Discord?Nick:Account.Substring(Account.IndexOf('/')+1);
        public string Name=>Alias!=""?Alias:discovered!=""?discovered:Fallback;
        public Observation Last {get;private set;}=Observation.Missing("Ожидание");
        public DateTime Checked {get;private set;}
        string discovered="";
        bool? known;
        int missing;
        double previous=-1e9,lastEvent=-1e9;
        public Contact(Service service,string input,string nick,string alias) {
            Kind=service;Alias=Clean(alias,32);
            string value=(input??"").Trim();
            if(value.Length>256)throw new FormatException("Ссылка слишком длинная.");
            if(service==Service.Steam) {
                if(Regex.IsMatch(value,@"^7656[0-9]{13}$"))value="profiles/"+value;
                value=Regex.Replace(value,@"^(?:https?://)?(?:www\.)?steamcommunity\.com/","",RegexOptions.IgnoreCase);
                var m=Regex.Match(value,@"^(profiles/7656[0-9]{13}|id/[a-zA-Z0-9_-]{2,64})/?(?:[?#].*)?$");
                if(!m.Success)throw new FormatException("Вставьте ссылку на профиль Steam или SteamID64.");
                Account=m.Groups[1].Value;
                if(Account.StartsWith("id/"))Account=Account.ToLowerInvariant();
                Nick="";
            }else{
                var m=Regex.Match(value,@"^(?:(?:https?://)?(?:(?:ptb|canary)\.)?discord\.com/channels/)?([1-9][0-9]{15,19})(?:/[0-9]+){0,2}/?$",RegexOptions.IgnoreCase);
                if(!m.Success||!ulong.TryParse(m.Groups[1].Value,out _))
                    throw new FormatException("Нужен ID сервера или ссылка на его канал.");
                Account=m.Groups[1].Value;
                Nick=Clean(nick,80);
                if(Nick=="")throw new FormatException("Укажите ник, как в виджете сервера.");
            }
        }
        public static string Clean(string s,int max){
            if(string.IsNullOrWhiteSpace(s))return "";
            string t=Regex.Replace(s,@"[\p{Cc}\u202a-\u202e\u2066-\u2069]","").Trim();
            if(t.Length<=max)return t;
            return t.Substring(0,char.IsHighSurrogate(t[max-1])?max-1:max);
        }
        public void Reset(){known=null;missing=0;Checked=default;Last=Observation.Missing("Ожидание");}
        public bool Observe(Observation obs,double now){
            Checked=DateTime.Now;
            Last=obs;
            if(obs.Name!="")discovered=obs.Name;
            // Lack of visibility never means offline. Reconnect after a long gap silently.
            if(now-previous>300)known=null;
            if(obs.State==Presence.Unknown){missing=0;return false;}
            previous=now;
            if(!obs.Online&&known==true&&++missing<2){
                Last=Observation.Missing("Уточняем статус");return false;
            }
            missing=0;
            bool arrival=obs.Online&&known==false&&now-lastEvent>180;
            known=obs.Online;
            if(arrival)lastEvent=now;
            return arrival;
        }
    }

    internal static partial class PublicProfiles
    {
        const int Limit=1024*1024;
        [DataContract] sealed class Member {
            [DataMember(Name="username")]public string Name=null;
            [DataMember(Name="status")]public string Status=null;
        }
        [DataContract] sealed class Widget {
            [DataMember(Name="id")]public string Id=null;
            [DataMember(Name="presence_count")]public int? Count=null;
            [DataMember(Name="members")]public Member[] Members=null;
        }
        static readonly HttpClient http=new HttpClient(new HttpClientHandler {
            AllowAutoRedirect=false,UseCookies=false,AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate
        }) {Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=Limit};
        public sealed class Batch {
            public Observation[] Values;
            public int Delay;
            public string[] Suggestions=Array.Empty<string>();
            public Batch(int count,string info,int delay){
                Delay=delay;Values=Enumerable.Repeat(Observation.Missing(info),count).ToArray();
            }
        }
        public static Observation Steam(byte[] data,string account) {
            var doc=new XmlDocument{XmlResolver=null};
            using(var xml=XmlReader.Create(new MemoryStream(data),new XmlReaderSettings{
                DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=Limit
            }))doc.Load(xml);
            string Field(string id)=>doc.SelectSingleNode("/profile/"+id)?.InnerText?.Trim()??"";
            string who=Field("steamID64");
            if(who=="" || (account.StartsWith("profiles/") && who!=account.Substring(9)))
                return Observation.Missing("Профиль не найден");
            if(Field("privacyState")!="public"||Field("visibilityState")!="3")return Observation.Missing("Профиль скрыт");
            string status=Field("onlineState").ToLowerInvariant();
            string name=Contact.Clean(Field("steamID"),48);
            switch(status){
                case "in-game": case "ingame":return new Observation(Presence.Playing,name);
                case "online":return new Observation(Presence.Here,name);
                case "offline":return new Observation(Presence.Offline,name);
                default:return Observation.Missing("Статус недоступен");
            }
        }
        public static Batch Discord(byte[] data,Contact[] users) {
            Widget w;
            using(var s=new MemoryStream(data))w=(Widget)new DataContractJsonSerializer(typeof(Widget)).ReadObject(s);
            if(w?.Members==null||w.Id!=users[0].Account)return new Batch(users.Length,"Виджет недоступен",120);
            var results=new Batch(users.Length,"Неполный список",45);
            var online=w.Members.Where(m=>!string.IsNullOrWhiteSpace(m?.Name)).ToArray();
            results.Suggestions=online.Select(m=>Contact.Clean(m.Name,80)).Distinct(StringComparer.Ordinal).OrderBy(n=>n).ToArray();
            for(int i=0;i<users.Length;i++){
                var matches=online.Where(m=>Contact.Clean(m.Name,80)==users[i].Nick).ToArray();
                if(matches.Length>1){results.Values[i]=Observation.Missing("Одинаковые ники");continue;}
                if(matches.Length==0){
                    if(w.Count.HasValue&&w.Count.Value<=online.Length&&online.Length<100)
                        results.Values[i]=new Observation(Presence.Offline);
                    continue;
                }
                Presence state;
                switch(matches[0].Status){
                    case "idle":state=Presence.Away;break;
                    case "dnd":state=Presence.Busy;break;
                    case "online":state=Presence.Here;break;
                    case "offline":state=Presence.Offline;break;
                    default:results.Values[i]=Observation.Missing("Нет статуса");continue;
                }
                results.Values[i]=new Observation(state,users[i].Nick);
            }
            return results;
        }
        public static async Task<Batch> Read(Contact[] users,CancellationToken cancel,string key="") {
            var first=users[0];
            bool steam=first.Kind==Service.Steam;
            bool web=key!=""&&users.All(c=>c.NumericSteam);
            try {
                using(var request=web?SummariesRequest(users,key):new HttpRequestMessage(HttpMethod.Get,first.Endpoint)){
                    request.Headers.UserAgent.ParseAdd("Umbra-Wallpaper/2.0");
                    using(var reply=await http.SendAsync(request,HttpCompletionOption.ResponseContentRead,cancel).ConfigureAwait(false)) {
                        if((int)reply.StatusCode==429){
                            var wait=reply.Headers.RetryAfter;
                            double delta=wait?.Delta?.TotalSeconds??(wait?.Date-DateTimeOffset.UtcNow)?.TotalSeconds??180;
                            return new Batch(users.Length,"Лимит запросов",(int)Math.Min(86400,Math.Max(120,delta+2)));
                        }
                        if(web&&((int)reply.StatusCode==401||(int)reply.StatusCode==403))return new Batch(users.Length,"Проверьте ключ API",900);
                        if(reply.StatusCode==HttpStatusCode.Forbidden||reply.StatusCode==HttpStatusCode.NotFound)
                            return new Batch(users.Length,steam?"Профиль недоступен":"Виджет закрыт или нет сервера",180);
                        if(!reply.IsSuccessStatusCode)return new Batch(users.Length,"Нет ответа сервиса",120);
                        byte[] bytes=await reply.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        if(!steam)return Discord(bytes,users);
                        if(web)return Summaries(bytes,users);
                        var batch=new Batch(users.Length,"",90);
                        var state=Steam(bytes,first.Account);
                        for(int i=0;i<users.Length;i++)batch.Values[i]=state;
                        return batch;
                    }
                }
            }catch(OperationCanceledException){return new Batch(users.Length,"Нет ответа",90);}
            catch(HttpRequestException e){
#if DIAGNOSTICS
                Console.Error.WriteLine(e.GetBaseException().Message);
#else
                _=e;
#endif
                return new Batch(users.Length,"Ошибка сети",90);
            }
            catch(Exception){return new Batch(users.Length,"Не удалось прочитать статус",150);}
        }
    }
}
