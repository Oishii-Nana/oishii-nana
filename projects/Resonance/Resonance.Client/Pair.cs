using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 readonly HttpClient http=new(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,AutomaticDecompression=System.Net.DecompressionMethods.GZip}){Timeout=TimeSpan.FromSeconds(4)};
 string revision="";
 bool leaving,connected,wasInteractive;
 DateTime fullAt;
 PairAccount legacy;
 PairAccount Account {
   get {
     if(cfg.Endpoint==ServiceAddress.Local)
       return legacy??=new(){Shares=cfg.Shares,Muted=cfg.Muted,FriendNotes=cfg.FriendNotes,Token=cfg.Token};
     if(!cfg.Services.TryGetValue(cfg.Endpoint,out var a))cfg.Services[cfg.Endpoint]=a=new();
     return a;
   }
 }
 record Card(string id,string name,string @ref);
 record GameIdentity(string name,uint home);
 record Peer(string uid,string link,bool online,Card[] cards,string pending=null,string receipt=null,Presence presence=null,bool? busy=null,string version=null,int compat=0,bool gear43=false,GameIdentity gameId44=null);
 record Ask(string from,string id,string @ref,string ticket,int ms,bool gear43=false);
 record State(string uid,string[] incoming,Peer[] friends,string[] blocked,Ask[] requests,bool unchanged=false,bool resend=false,bool offline=false,int protocol=0,bool mapGate=false,bool sync38=false,string base40=null,string[] order40=null,bool ids44=false,int? population45=null);
 State state;
 const string OnlineHeader45="X-Resonance-Online";
 const string Unknown45="全服在线：--";
 int? population45;
 string label45=Unknown45;
 void DrawOnline45(){
   var text=cfg.Paused||state==null||discard||leaving?Unknown45:label45;
   float right=ImGui.GetCursorPosX()+ImGui.GetContentRegionAvail().X;
   float x=right-ImGui.CalcTextSize(text).X;
   if(ImGui.GetItemRectMax().X+ImGui.GetStyle().ItemSpacing.X<=ImGui.GetWindowPos().X+x)
     ImGui.SameLine(x);
   else ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(),x));
   ImGui.TextUnformatted(text);
 }
 string netStatus="连接中",target="",result="",friendQuery="",actionQuery="";
 Task<State> call;
 DateTime poll;
 long sent,receivedBase;
 bool dirty;
 readonly Dictionary<string,string> refs=new();
 HashSet<string> DeniedCategories(Peer f){
   Account.DeniedCategories??=new();
   if(!Account.DeniedCategories.TryGetValue(f.link,out var denied))Account.DeniedCategories[f.link]=denied=new();
   denied.IntersectWith(PeerCategoryPolicy.All);
   return denied;
 }
 bool PeerCategoryAllowed(Peer f,string category)=>PeerCategoryPolicy.Allows(DeniedCategories(f),category);
 string ModScope(Peer p)=>cfg.Endpoint+"|"+p.link;
 bool ShareGameId(Peer p)=>!string.IsNullOrEmpty(p.link)&&!cfg.HiddenGameId44.Contains(ModScope(p));
 string AutoId(Peer p)=>cfg.AutoIds44.GetValueOrDefault(ModScope(p),"");
 string FriendTitle(Peer p){
   var note=Account.FriendNotes.GetValueOrDefault(p.link,"");
   var id=AutoId(p);
   return !string.IsNullOrWhiteSpace(note)?note:id.Length>0?id:p.uid;
 }
 bool ShowModName(Peer p)=>!string.IsNullOrEmpty(p.link)&&cfg.ModNameLinks?.Contains(ModScope(p))==true;
 static string ActionLabel(string action,string mod){
   if(string.IsNullOrWhiteSpace(mod)||mod.Any(char.IsControl)||mod.Contains("://")||mod.Contains('\\')||mod.StartsWith('/')||mod.Length>1024)return action;
   int room=224-action.Length-3;
   if(room<3)return action;
   if(mod.Length>room){int n=room-1;if(char.IsHighSurrogate(mod[n-1]))n--;mod=mod[..n]+"…";}
   return mod+" · "+action;
 }
 static Card Project(ActionRow row,string key,HashSet<string> grants,string tag){
   if(!grants.Contains("v:"+key))return null;
   return new(row.Id.ToString(),row.Name,row.Cmd.Length>0&&grants.Contains("r:"+key)?tag:null);
 }
 bool Ready(){
   try{return Live&&!cfg.Paused&&objects.LocalPlayer!=null&&current!=Guid.Empty&&Collection().Item1==current;}
   catch{return false;}
 }
 // Only real user operations lock the buttons. Serialize clicks with a background sync.
 Dictionary<string,List<Card>> baseline38;
 string catalogId38;
 long active38;
 bool lastBusy38;
 bool Busy38=>Blocked||running!=null||queued!=null||!Interactive;
 int quiet40;
 int Interval40(){var normal=Interval38();return normal==3&&quiet40>=5?5:normal;}
 int Interval38()=>open||Environment.TickCount64<active38||pendingClick!=null||dirty||state==null?1:state.friends.Any(f=>f.online)?2:3;
 record Change38(string[] remove,Card[] put);
 static Dictionary<string,Change38> Changes38(Dictionary<string,List<Card>> before,Dictionary<string,List<Card>> after){
   var result=new Dictionary<string,Change38>();
   foreach(var link in before.Keys.Union(after.Keys)){
     var prev=before.GetValueOrDefault(link)??new();
     var next=after.GetValueOrDefault(link)??new();
     if(prev.SequenceEqual(next))continue;
     var old=new Dictionary<string,Card>();
     foreach(var item in prev)old[item.id]=item;
     var remove=old.Keys.Except(next.Select(x=>x.id)).ToArray();
     var put=next.Where(x=>old.GetValueOrDefault(x.id)!=x).ToArray();
     if(remove.Length+put.Length>0)result[link]=new(remove,put);
   }
   return result;
 }
 record Click(string Op,string Peer,string Id,string Tag,string Link,string Owner,long Until);
 Click pendingClick;
 bool syncing;
 bool UserBusy=>pendingClick!=null||call!=null&&!syncing;
 void Submit(string op,string peer,string id="",string tag=""){
   if(UserBusy||!Interactive||state==null||discard||leaving)return;
   if(call==null){Send(op,peer,id,tag);return;}
   pendingClick=new(op,peer,id,tag,state.friends.FirstOrDefault(f=>f.uid==peer)?.link,state.uid,Environment.TickCount64+4000);
 }
 void FlushClick(){
   var c=pendingClick;pendingClick=null;
   if(c==null||state==null||!Interactive||discard||leaving)return;
   var f=state.friends.FirstOrDefault(x=>x.uid==c.Peer);
   bool valid=c.Op switch{
     "remove" or "block"=>f!=null&&f.link==c.Link,
     "ask" or "askGear"=>f!=null&&f.link==c.Link&&f.pending==null,
     "accept" or "reject"=>state.incoming.Contains(c.Peer),
     "invite"=>f==null&&!state.incoming.Contains(c.Peer)&&!state.blocked.Contains(c.Peer),
     "unblock"=>state.blocked.Contains(c.Peer),
     _=>false
   };
   if(!valid||c.Owner!=state.uid||Environment.TickCount64>=c.Until){result="操作已过期或好友状态变化，请重试";return;}
   Send(c.Op,c.Peer,c.Id,c.Tag);
 }

 void Send(string op="sync",string peer="",string id="",string tag="",string outcome=""){
   if(call!=null||!localServer||conflict||!Interactive&&op!="sync")return;
   if(op is "ask" or "askGear"){var selected=state?.friends.FirstOrDefault(f=>f.uid==peer);if(op=="askGear"&&(selected?.gear43!=true||!id.StartsWith("d",StringComparison.Ordinal))){result="仅装备需要双方和配对服务支持新版";return;}if(Blocked||selected==null||selected.busy==true||selected.compat is not (0 or 38)||!selected.online||!PeerOK(selected)||Account.Muted.Contains(selected.link)||!selected.cards.Any(c=>c.id==id&&c.@ref==tag&&!string.IsNullOrEmpty(tag)))return;Log("发出互动请求 · "+peer);}
   if(Account.Token.Length==0){
     Account.Token=Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
     if(cfg.Endpoint==ServiceAddress.Local)cfg.Token=Account.Token;
     Save();
   }
   syncing=op=="sync";
   connected=true;
   if(!syncing)active38=Environment.TickCount64+7000;
   bool advanced=state?.sync38==true;
   if(!advanced){baseline38=null;catalogId38=null;}
   var statusFor=advanced&&Interactive?state.friends.Where(f=>!Account.Muted.Contains(f.link)).Select(f=>f.link).ToArray():Array.Empty<string>();
   lastBusy38=Busy38;
   var idsFor=advanced&&state.ids44&&Interactive?state.friends.Where(f=>ShareGameId(f)&&!Account.Muted.Contains(f.link)).Select(f=>f.link).ToArray():Array.Empty<string>();
   var gameId44=idsFor.Length>0&&!Blocked&&objects.LocalPlayer is {} me&&me.HomeWorld.IsValid?new GameIdentity(me.Name.TextValue,me.HomeWorld.RowId):null;
   var status=advanced?new{version="0.1.46.0",compat=38,gear43=true,gameId44,idsFor,busy=lastBusy38,statusFor}:null;
   var audience=cfg.SameMap&&supportsMap&&state!=null?state.friends.Where(f=>ShareGameId(f)&&!Account.Muted.Contains(f.link)).Select(f=>f.link).ToArray():null;
   if(op=="sync"&&(!advanced||baseline38!=null)&&state!=null&&!dirty&&DateTime.UtcNow<fullAt&&revision!=""){
     sent=Environment.TickCount64;
     if(advanced)call=Request(Account.Token,new{op,reuse=true,revision,protocol=31,presence=MyPresence(),audience,sameMap=cfg.SameMap,status,baseCatalog=catalogId38});
     else call=Request(Account.Token,!cfg.SameMap?(object)new{op,reuse=true,revision,protocol=31}:new{op,reuse=true,revision,protocol=31,presence=MyPresence(),audience,sameMap=cfg.SameMap});
     return;
   }
   bool patch=advanced&&syncing&&baseline38!=null&&DateTime.UtcNow<fullAt;
   if(!patch)fullAt=DateTime.UtcNow.AddSeconds(24+Random.Shared.Next(4));
   var shares=new Dictionary<string,List<Card>>();
   var keep=new HashSet<string>();
   var ready=Interactive&&ActionReady();
   var candidates=ready?rows.Where(r=>active.ContainsKey(r.Id)&&CanDirect(r)).Select(r=>(row:r,key:active[r.Id].Key())).ToArray():null;
   var catalog=!Interactive?null:cfg.Access.PeerCatalog(designs,bodies,cfg.Routines).Where(x=>CatalogReady(x.Id)).ToArray();
   if(Interactive&&state!=null)foreach(var f in state.friends){
     if(Account.Muted.Contains(f.link)||!PeerOK(f)||f.uid==peer&&(op=="remove"||op=="block"))continue;
     var list=shares[f.link]=new();
     foreach(var c in catalog.Where(x=>PeerCategoryAllowed(f,PeerCategoryPolicy.Category(x.Id)))){
       string key=f.link+":"+c.Id,nonce=null;
       if(PeerCatalogAllowed(f,c.Id)&&PeerDependency(f,c.Id,ready)){
         keep.Add(key);
         if(!refs.TryGetValue(key,out nonce))refs[key]=nonce=Guid.NewGuid().ToString("N").ToUpperInvariant();
       }
       if(nonce!=null)list.Add(new(c.Id,c.Label.Length<=224?c.Label:c.Label.Substring(0,220)+"…",nonce));
     }
     foreach(var rule in cfg.Shortcuts.Where(x=>x.Enabled&&CurrentEffect(x.Id)&&PeerCategoryAllowed(f,"转义"))){
       string nonce=null;
       if(PeerCommand(f,rule.Command,ready)){
         var slot=f.link+":"+rule.Id;
         keep.Add(slot);
         if(!refs.TryGetValue(slot,out nonce))refs[slot]=nonce=Guid.NewGuid().ToString("N").ToUpperInvariant();
       }
       if(nonce!=null)list.Add(new(rule.Id,rule.PublicLabel(),nonce));
     }
     if(!ready||!PeerCategoryAllowed(f,"动作"))continue;
     bool showMod=ShowModName(f);
     foreach(var (r,k) in candidates){
       var name=showMod&&hits.TryGetValue(r.Id,out var hit)?ActionLabel(r.Name,hit.Name):r.Name;
       var card=new Card(r.Id.ToString(),name,"yes");
       if(card.@ref!=null){
         var slot=f.link+":"+k;
         keep.Add(slot);
         if(!refs.TryGetValue(slot,out var nonce))refs[slot]=nonce=Guid.NewGuid().ToString("N").ToUpperInvariant();
         card=card with {@ref=nonce};
       }
       list.Add(card);
     }
   }
   foreach(var k in refs.Keys.Where(k=>!keep.Contains(k)).ToArray())refs.Remove(k);
   dirty=false;sent=Environment.TickCount64;
   if(advanced){
     var catalogPatch=patch?Changes38(baseline38,shares):null;
     var baseCatalog=catalogId38;
     catalogId38=Guid.NewGuid().ToString("N");
     baseline38=shares;
     call=Request(Account.Token,new{op,protocol=31,presence=MyPresence(),audience,sameMap=cfg.SameMap,peer,shares=patch?null:shares,id,@ref=tag,outcome,revision,status,baseCatalog,catalogId=catalogId38,catalogPatch});
   }else call=Request(Account.Token,!cfg.SameMap?(object)new{op,protocol=31,peer,shares,id,@ref=tag,outcome,revision=state==null?null:revision}:new{op,protocol=31,presence=MyPresence(),audience,sameMap=cfg.SameMap,peer,shares,id,@ref=tag,outcome,revision=state==null?null:revision});
   if(op!="sync"&&op!="dismiss")result=op is "ask" or "askGear"?"正在发送指令…":"请求处理中";
 }
 async Task<State> Request(string token,object payload){
   using var req=new HttpRequestMessage(HttpMethod.Post,cfg.Endpoint+"/v1/pair");
   req.Headers.Authorization=new("Bearer",token);
   var prior=state;
   var priorRev=prior==null?"":revision;
   req.Headers.Add("X-Resonance-Delta","40");
   req.Headers.Add(OnlineHeader45,"1");
   if(priorRev.Length!=0)req.Headers.Add("X-Resonance-Base",priorRev);
   req.Content=JsonContent.Create(payload);
   using var res=await http.SendAsync(req,stop.Token).ConfigureAwait(false);
   res.EnsureSuccessStatusCode();
   var next=await res.Content.ReadFromJsonAsync<State>().ConfigureAwait(false)??throw new InvalidOperationException();
   if(next.base40!=null)next=Merge40(prior,priorRev,next);
   if(res.Headers.TryGetValues("X-Resonance-Revision",out var keys))revision=keys.First();
   else if(!res.Headers.Contains("X-Resonance-Unchanged"))revision="";
   int? count=res.Headers.TryGetValues(OnlineHeader45,out var values)?Online45.Parse(values.FirstOrDefault()):null;
   return count.HasValue?next with {population45=count}:next;
 }
 static State Merge40(State prior,string priorRev,State next){
   if(prior==null||prior.uid!=next.uid||priorRev.Length==0||priorRev!=next.base40||next.order40==null||next.friends==null||next.order40.Length>64)throw new InvalidOperationException();
   var old=prior.friends.ToDictionary(f=>f.link);
   var changes=next.friends.ToDictionary(f=>f.link);
   var merged=new List<Peer>();
   foreach(var link in next.order40){
     old.Remove(link,out var previous);
     changes.Remove(link,out var update);
     var peer=update??previous;
     if(peer==null||previous!=null&&previous.uid!=peer.uid)throw new InvalidOperationException();
     if(peer.cards==null)peer=peer with {cards=previous?.cards??throw new InvalidOperationException()};
     if(!peer.online&&peer.cards.Length>0)throw new InvalidOperationException();
     merged.Add(peer);
   }
   if(changes.Count!=0||merged.Select(f=>f.link).Distinct().Count()!=merged.Count)throw new InvalidOperationException();
   return next with {friends=merged.ToArray(),base40=null,order40=null};
 }
 void NetworkTick(){
   if(wasInteractive!=Interactive){wasInteractive=Interactive;ResetSession();}
   if(discard||!Interactive||state==null)pendingClick=null;
   if(call!=null&&call.IsCompleted){
     syncing=false;
     try{
       var fresh=call.GetAwaiter().GetResult();
       if(population45!=fresh.population45){
         population45=fresh.population45;
         label45=population45 is int n?$"全服在线：{n} 人":Unknown45;
       }
       quiet40=fresh.unchanged&&!discard&&!leaving?Math.Min(5,quiet40+1):0;
       if(discard||leaving||fresh.resend||fresh.unchanged){
         if(discard||leaving||!fresh.unchanged){supportsMap=supports31=false;CancelPeer();refs.Clear();discard=false;state=null;revision="";dirty=true;}
         leaving=false;call=null;poll=DateTime.UtcNow.AddSeconds(Interval40());FlushClick();return;
       }
       if(fresh.requests==null||fresh.friends.Any(f=>string.IsNullOrEmpty(f.link)))throw new InvalidOperationException();
       supports31=fresh.protocol==31;supportsMap=supports31&&fresh.mapGate;failures=0;if(fresh.ids44!=state?.ids44||fresh.sync38&&state?.sync38!=true||state==null||!state.friends.Select(x=>(x.presence,x.gameId44)).SequenceEqual(fresh.friends.Select(x=>(x.presence,x.gameId44)))||!state.friends.Select(x=>x.link).SequenceEqual(fresh.friends.Select(x=>x.link)))dirty=true;state=fresh;receivedBase=sent;
       bool noted=false;
       foreach(var friend in fresh.friends){
         if(!friend.online||Account.Muted.Contains(friend.link))continue;
         if(GameId(friend) is {} gameId&&AutoId(friend)!=gameId){
           cfg.AutoIds44[ModScope(friend)]=gameId;noted=true;
         }
       }
       if(noted){filtered=null;Save();}
       netStatus="已连接   UID "+state.uid;
       if(!syncSeen){syncSeen=true;logger.Information("Resonance 0.1.46.0 sync OK; modern={Modern}; paused={Paused}; second={Second}",supports31,cfg.Paused,profile.Test);}
       if(result=="正在发送指令…")result="";
       else if(result=="请求处理中")result="已处理";
     }catch(Exception ex){supportsMap=supports31=false;discard=false;failures=Math.Min(5,failures+1);CancelPeer();leaving=false;revision="";state=null;refs.Clear();netStatus=ServiceAddress.Failure(ex,cfg.Endpoint);result="";}
     call=null;poll=DateTime.UtcNow.AddSeconds(state==null?Guard32.Backoff(failures,Random.Shared.NextDouble()):Interval40());
   }
   if(call==null&&pendingClick!=null)FlushClick();
   if(!Guard32.CanConnect(localServer,conflict,objects.LocalPlayer!=null)){
     if(connected&&call==null){
       connected=false;leaving=true;
       call=Request(Account.Token,new{op="leave"});
     }
     CancelPeer();state=null;refs.Clear();netStatus=cfg.Paused?"已关闭":"等待角色就绪";poll=DateTime.MinValue;return;}
   if(Interactive&&call==null&&state?.requests.Length>0&&approval46==null)return;
   if(call==null&&state!=null&&failures==0&&(open||state.sync38&&lastBusy38!=Busy38)&&Environment.TickCount64-sent>=1000)poll=DateTime.MinValue;
   if(call==null&&((state!=null&&dirty&&failures==0)||DateTime.UtcNow>=poll))Send();
 }
}
