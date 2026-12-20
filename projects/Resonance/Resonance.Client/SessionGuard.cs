using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 bool conflict,discard;
 int failures;
 string lastCharacter="";
 long sourceDue,depDue;
 string deps="";

 internal void AfterSwitch(){ListenOff();cfg.Paused=true;}
 bool ActionReady()=>StableIndex&&Ready();
 bool CatalogReady(string id){
   if(!id.StartsWith("c"))return true;
   if(!CurrentEffect(id))return false;
   var r=cfg.Routines.FirstOrDefault(x=>"c"+x.Id==id);
   return r!=null&&Routine.Parse(r.Steps).All(s=>s.Kind!=StepKind.Emote||emotes.Find(s.Value) is {} e&&PlayIds(e.Command).Length>0);
 }
 bool CatalogAllowed(HashSet<string> g,string id){
   if(id==null||id.Length!=33)return false;
   bool enabled=id[0]=='c'?CatalogReady(id):Guid.TryParseExact(id[1..],"N",out var key)&&
     (id[0]=='b'?bodies.ContainsKey(key)&&cfg.Access.Bodies.Contains(key):id[0]=='d'&&designs.ContainsKey(key)&&cfg.Access.Designs.Contains(key));
   return Guard32.Permit(enabled,!cfg.Paused&&localServer&&state!=null,cfg.SharedPresets,g,id);
 }
 bool PeerCatalogAllowed(Peer f,string id){
   if(id==null||id.Length!=33)return false;
   if(id[0]=='c')return PeerCategoryAllowed(f,"组合")&&CatalogReady(id)&&PeerDependency(f,id);
   if(!Guid.TryParseExact(id[1..],"N",out var key))return false;
   return id[0]=='b'?PeerCategoryAllowed(f,"c+")&&cfg.Access.Bodies.Contains(key)&&bodies.ContainsKey(key)
     :id[0]=='d'&&PeerCategoryAllowed(f,"gla")&&cfg.Access.Designs.Contains(key)&&designs.ContainsKey(key);
 }
 void InitSharing(){
   if(!cfg.SplitDone){
     Account.Archived??=new();
     foreach(var (link,g) in Account.Shares){
       void ArchiveGrant(string key){if(g.Contains(key)){if(!Account.Archived.TryGetValue(link,out var set))Account.Archived[link]=set=new();set.Add(key);g.Remove(key);}}
       foreach(var r in cfg.Routines.Where(x=>!x.Shared))ArchiveGrant("r:c"+r.Id);
       foreach(var r in cfg.Shortcuts.Where(x=>!x.Tell))ArchiveGrant("r:"+r.Id);
     }
     cfg.SplitDone=true;
   }
   if(cfg.Access.Designs.Count+cfg.Access.Bodies.Count==0)cfg.SharedPresets=true;
   var receipt=Path.Combine(profile.Folder,"approve31.txt");
   if(!profile.Test&&!cfg.SharedPresets&&File.Exists(receipt)){
     var ids=cfg.Access.Designs.Select(x=>"d"+x.ToString("N")).Concat(cfg.Access.Bodies.Select(x=>"b"+x.ToString("N"))).OrderBy(x=>x,StringComparer.Ordinal);
     var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("|",ids))));
     if(File.ReadAllText(receipt).Trim()==hash)cfg.SharedPresets=true;
   }
   cfg.Paused=!Guard32.Started(cfg.Offline,cfg.Paused,cfg.AutoSync,LegacyHold);poll=DateTime.UtcNow.AddMilliseconds(Random.Shared.Next(100,850));
 }
 void SharedSwitch(){
   if(cfg.SharedPresets)return;
   Wrap($"保留旧授权。切换后 {cfg.Access.Designs.Count} 个 gla、{cfg.Access.Bodies.Count} 个 c+ 对全部未暂停好友可执行。");
   if(ImGui.Button("确认将上述预设共享给所有好友")){cfg.SharedPresets=true;ResetSession();Save();}
 }
 void CancelPeer(){
   if(running?.Link!=null)EndRoutine("同步或授权变更，组合已停止");
 }
 void ResetSession(){
   supportsMap=supports31=false;CancelPeer();discard=call!=null;state=null;refs.Clear();revision="";dirty=true;failures=0;
   poll=DateTime.UtcNow.AddMilliseconds(Random.Shared.Next(50,550));
 }
 ulong observed;
 void IdentityTick(){
   if(client.MapId!=lastMap){
     lastMap=client.MapId;
     tell=null;queued=null;
     if(cfg.SameMap){ResetSession();if(cfg.SameMap&&running?.Sender!=null)EndRoutine("地图变更");}
   }
   var p=objects.LocalPlayer;
   var who=p!=null&&p.HomeWorld.IsValid?(observed==p.GameObjectId&&lastCharacter!=""?lastCharacter:Shortcut.Character(p.Name.TextValue,p.HomeWorld.Value.Name.ExtractText())):null;
   observed=p?.GameObjectId??0;
   conflict=who==null||!string.IsNullOrEmpty(cfg.BoundCharacter)&&cfg.BoundCharacter!=who;
   if(who!=null&&lastCharacter!=""&&lastCharacter!=who){cfg.Paused=true;ListenOff();ResetSession();lastCharacter="";first=true;}
   if(who!=null)lastCharacter=who;
 }
 void Binding(){
   Wrap("当前档案绑定："+(string.IsNullOrEmpty(cfg.BoundCharacter)?"按启动顺序":cfg.BoundCharacter));
   if(string.IsNullOrEmpty(cfg.BoundCharacter)){
     if(lastCharacter!=""&&ImGui.Button("仅允许当前角色使用此档")){cfg.BoundCharacter=lastCharacter;Halt();}
   }else if(ImGui.Button("解除绑定并暂停")){cfg.BoundCharacter="";Halt();}
 }
 void Dependencies(){
   if(ImGui.SmallButton("重新检测依赖")){depDue=sourceDue=0;if(scan==null&&!Blocked)first=true;}
   if(Environment.TickCount64>=depDue){
     depDue=Environment.TickCount64+30000;
     string Check(string id,Func<bool> ready,Func<bool> read){
       try{
         var plugin=pi.InstalledPlugins.FirstOrDefault(x=>x.InternalName.Equals(id,StringComparison.OrdinalIgnoreCase));
         if(plugin==null)return id+" · 未安装或未找到";
         if(!plugin.IsLoaded)return id+" · 未启用";
         if(!ready())return id+" · 接口不兼容";
         try{return id+(read()?" · 读取正常":" · 读取失败");}catch{return id+" · 读取失败";}
       }catch{return id+" · 接口检查失败";}
     }
     deps=Check("Penumbra",()=>pi.GetIpcSubscriber<string>("Penumbra.GetModDirectory").HasFunction&&pi.GetIpcSubscriber<Dictionary<string,string>>("Penumbra.GetModList").HasFunction,()=>!string.IsNullOrWhiteSpace(pi.GetIpcSubscriber<string>("Penumbra.GetModDirectory").InvokeFunc()))+"\n"+
       Check("Glamourer",()=>pi.GetIpcSubscriber<Dictionary<Guid,string>>("Glamourer.GetDesignList.V2").HasFunction&&pi.GetIpcSubscriber<Guid,int,uint,ulong,int>("Glamourer.ApplyDesign").HasFunction,()=>RefreshDesigns()>=0)+"\n"+
       Check("CustomizePlus",()=>pi.GetIpcSubscriber<IList<(Guid,string,string,List<(string,ushort,byte,ushort)>,int,bool)>>(BodyApi+"GetList").HasFunction&&pi.GetIpcSubscriber<ushort,string,(int,Guid?)>(BodyApi+"SetTemporaryProfileOnCharacter").HasFunction,()=>RefreshBodies()>=0);
   }
   ImGui.TextUnformatted(deps);
 }
 void RefreshSources(){
   if(!loaded||!Live||Blocked||cfg.Paused&&page!="外观"&&page!="体型"||Environment.TickCount64<sourceDue)return;
   sourceDue=Environment.TickCount64+15000+Random.Shared.Next(1000);
   var d=designs.ToArray();var b=bodies.ToArray();
   RefreshDesigns();RefreshBodies();
   if(!d.SequenceEqual(designs)||!b.SequenceEqual(bodies)){dirty=true;refs.Clear();}
 }
}
