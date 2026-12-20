using System;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 readonly IClientState client;
 record Presence(string name,uint home,uint map);
 uint lastMap;

 bool supports31,supportsMap;
 Presence MyPresence(){
   if(!cfg.SameMap||!Interactive||!supportsMap||!cfg.SendIdentity||Blocked||client.MapId==0||objects.LocalPlayer is not {} p||!p.HomeWorld.IsValid)return null;
   return new(p.Name.TextValue,p.HomeWorld.RowId,client.MapId);
 }
 bool VisibleHere(string name,uint world){
   if(Blocked||client.MapId==0)return false;
   try{return objects.OfType<IPlayerCharacter>().Count(p=>p.HomeWorld.IsValid&&TellPolicy.Match(name,world,p.Name.TextValue,p.HomeWorld.RowId))==1;}
   catch{return false;}
 }
 string GameId(Peer peer){
   var name=peer?.gameId44?.name??peer?.presence?.name;
   var home=peer?.gameId44?.home??peer?.presence?.home??0;
   if(string.IsNullOrWhiteSpace(name)||home==0||home>ushort.MaxValue)return null;
   try{return Shortcut.Character(name,data.GetExcelSheet<Lumina.Excel.Sheets.World>().GetRow(home).Name.ExtractText());}
   catch{return null;}
 }
 bool ChannelMap(string name,uint world)=>VisibleHere(name,world);
 bool PeerOK(Peer f){
   if(!cfg.SameMap&&cfg.Denied.Count==0)return true;
   if(!cfg.SameMap)return GameId(f) is {} identity&&Guard32.Identity(identity,cfg.Denied);
   if(f==null||!ShareGameId(f)||!supportsMap||!cfg.SendIdentity||f?.presence is not {} x||!f.online||x.home==0||string.IsNullOrEmpty(x.name))return false;
   if(!Guard32.Map(cfg.SameMap,client.MapId,x.map)||cfg.SameMap&&!VisibleHere(x.name,x.home))return false;
   try{
     var home=data.GetExcelSheet<Lumina.Excel.Sheets.World>().GetRow(x.home).Name.ExtractText();
     return Shortcut.Character(x.name,home) is {} key&&Guard32.Identity(key,cfg.Denied);
   }catch{return false;}
 }
}
