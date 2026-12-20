using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 readonly IPartyList party;
 static readonly string[] scopes={"仅白名单可控制","仅游戏好友可控制","仅小队可控制","所有人可控制"};
 unsafe bool MayTell(string who,uint world){
   if(string.IsNullOrEmpty(who)||world==0||world>ushort.MaxValue||objects.LocalPlayer==null)return false;
   int split=who.IndexOf('@');
   if(split<=0||split==who.Length-1)return false;
   var name=who[..split];
   if(!Guard32.Identity(who,cfg.Denied)||cfg.SameMap&&!ChannelMap(name,world)||objects.LocalPlayer is not {} me||!me.HomeWorld.IsValid||TellPolicy.Match(name,world,me.Name.TextValue,me.HomeWorld.RowId))return false;
   bool friend=false,member=false;
   try{
     if(cfg.Scope==TellScope.Friends){
       var list=InfoProxyFriendList.Instance();
       if(list==null||list->CharData==null||list->EntryCount==0)return false;
       var entry=list->GetEntryByName(name,(ushort)world);
       friend=entry!=null&&entry->ContentId!=0&&!entry->WaitingForFriendListApproval
         &&TellPolicy.Match(name,world,entry->NameString,entry->HomeWorld);
     }else if(cfg.Scope==TellScope.Party){
       var count=party.Length;
       if(count<2||count>8)return false;
       for(int i=0;i<count;i++){
         var p=party[i];
         if(p!=null&&TellPolicy.Match(name,world,p.Name.TextValue,p.World.RowId)){member=true;break;}
       }
     }
     return TellPolicy.Allows(cfg.Scope,true,cfg.TellList.Contains(who),friend,member);
   }catch{return false;}
 }
 void ScopePicker(){
   ImGui.SetNextItemWidth(210);
   if(ImGui.BeginCombo("发言控制范围",scopes[(int)cfg.Scope])){
     try{
       for(int i=0;i<scopes.Length;i++){
         if(!ImGui.Selectable(scopes[i],i==(int)cfg.Scope)||i==(int)cfg.Scope)continue;
         CancelSpeech();
         if(running is {Sender:not null,Link:null})EndRoutine("控制范围已改变");
         cfg.Scope=(TellScope)i;Save();
         tellStatus="发言范围已更新";
       }
     }finally{ImGui.EndCombo();}
   }
   Limits();
   if(cfg.Scope==TellScope.Everyone)Accent("注意：任何在选中频道发言并知道关键词的玩家都能触发所选类别中的全部本地项目。");
   else Wrap(cfg.Scope switch {
     TellScope.Friends=>"仅 FF14 游戏好友，不含待确认申请。无法核实好友身份时拒绝。",
     TellScope.Party=>"仅当前小队，不包括其他联盟小队。离队后失效。",
     _=>"只接受下方白名单中的角色，按角色名和原始服务器核对。"
   });
 }
}
