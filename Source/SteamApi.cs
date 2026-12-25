using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

namespace Umbra
{
    internal static partial class PublicProfiles
    {
        public static bool IsKey(string key)=>Regex.IsMatch(key??"", @"\A[0-9a-fA-F]{32}\z");
        [DataContract] sealed class Player {
            [DataMember(Name="steamid")]public string Id=null;
            [DataMember(Name="personaname")]public string Name=null;
            [DataMember(Name="communityvisibilitystate")]public int Visibility=0;
            [DataMember(Name="personastate")]public int? State=null;
            [DataMember(Name="gameid")]public string Game=null;
        }
        [DataContract] sealed class Players {
            [DataMember(Name="players")]public Player[] Items=null;
        }
        [DataContract] sealed class SummariesResult {
            [DataMember(Name="response")]public Players Payload=null;
        }
        internal static HttpRequestMessage SummariesRequest(Contact[] users,string key){
            if(!IsKey(key)||users.Length==0||users.Any(c=>!c.NumericSteam))throw new ArgumentException();
            string ids=string.Join(",",users.Select(c=>c.Account.Substring(9)));
            var request=new HttpRequestMessage(HttpMethod.Get,"https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v2/?steamids="+ids);
            request.Headers.Add("x-webapi-key",key);
            return request;
        }
        internal static Batch Summaries(byte[] data,Contact[] users){
            SummariesResult result;
            using(var src=new MemoryStream(data))result=(SummariesResult)new DataContractJsonSerializer(typeof(SummariesResult)).ReadObject(src);
            if(result?.Payload?.Items==null)return new Batch(users.Length,"Ошибка API",120);
            var batch=new Batch(users.Length,"Профиль не найден",45);
            for(int i=0;i<users.Length;i++){
                var p=result.Payload.Items.FirstOrDefault(x=>x!=null&&"profiles/"+x.Id==users[i].Account);
                if(p==null)continue;
                if(p.Visibility!=3||p.State==null||p.State<0||p.State>6){
                    batch.Values[i]=Observation.Missing("Статус скрыт");continue;
                }
                var state=p.State==0?Presence.Offline:!string.IsNullOrEmpty(p.Game)&&p.Game!="0"?Presence.Playing:
                    p.State==2?Presence.Busy:(p.State==3||p.State==4)?Presence.Away:Presence.Here;
                batch.Values[i]=new Observation(state,Contact.Clean(p.Name,48));
            }
            return batch;
        }
    }
}
