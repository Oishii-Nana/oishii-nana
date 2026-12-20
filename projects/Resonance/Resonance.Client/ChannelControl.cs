using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 static readonly (XivChatType kind,string name)[] channels={
   (XivChatType.TellIncoming,"私聊"),
   (XivChatType.Say,"说话"),
   (XivChatType.Yell,"呼喊"),
   (XivChatType.Shout,"喊话"),
   (XivChatType.Party,"小队"),
   (XivChatType.CrossParty,"跨服队"),
   (XivChatType.Alliance,"联盟"),
   (XivChatType.FreeCompany,"部队"),
   (XivChatType.NoviceNetwork,"新人"),
   (XivChatType.PvPTeam,"PvP战队"),
   (XivChatType.CustomEmote,"自定义情感动作"),
   (XivChatType.CrossLinkShell1,"CWLS1"),
   (XivChatType.CrossLinkShell2,"CWLS2"),
   (XivChatType.CrossLinkShell3,"CWLS3"),
   (XivChatType.CrossLinkShell4,"CWLS4"),
   (XivChatType.CrossLinkShell5,"CWLS5"),
   (XivChatType.CrossLinkShell6,"CWLS6"),
   (XivChatType.CrossLinkShell7,"CWLS7"),
   (XivChatType.CrossLinkShell8,"CWLS8"),
 };
 bool Selected(XivChatType k)=>channels.Any(x=>x.kind==k)&&cfg.Channels.Contains(k.ToString());
 bool ScopeConfirmed()=>channels.Where(x=>Selected(x.kind)&&x.kind!=XivChatType.TellIncoming).All(x=>cfg.ConfirmedChannels.Contains(x.kind.ToString()));
 bool ListeningActive=>listen&&!conflict&&!LegacyHold&&objects.LocalPlayer!=null&&EmoteLookup.ValidPrefix(cfg.TellPrefix)&&channels.Any(x=>Selected(x.kind))&&ScopeConfirmed()&&!(cfg.Scope==TellScope.Whitelist&&cfg.TellList.Count==0);
 readonly Dictionary<int,long> seen=new();
 bool Duplicate(string who,string body,object timestamp){
   long now=Environment.TickCount64;
   foreach(var k in seen.Where(p=>p.Value<=now).Select(p=>p.Key).ToArray())seen.Remove(k);
   return seen.Count>=256||!seen.TryAdd(HashCode.Combine(who,body,timestamp),now+30000);
 }
 void ListenOff(){listen=false;CancelSpeech();}
 void CancelSpeech(){
   queued=null;tell=null;
   if(running is {Sender:not null,Link:null})EndRoutine("频道监听已停止");
 }
 void ChannelControls(bool valid){
   ImGui.Separator();
   var reason=!valid?"请先保存关键词":conflict||LegacyHold?"请先核对角色和档案":objects.LocalPlayer==null?"请先登录":cfg.Scope==TellScope.Whitelist&&cfg.TellList.Count==0?"请在发言控制的白名单中添加身份":!channels.Any(x=>Selected(x.kind))?"请选择频道":"";
   bool wider=channels.Any(x=>x.kind!=XivChatType.TellIncoming&&Selected(x.kind)&&!cfg.ConfirmedChannels.Contains(x.kind.ToString()));
   if(wider)Wrap("确认前暂停监听。将扩大到所选非私聊频道，范围："+scopes[(int)cfg.Scope]+"。公开频道中的关键词对他人可见。");
   Wrap("本地监听，无需配对、连接共鸣服务器或对方安装共鸣。范围内玩家可触发所选类别的全部项目，包括未共享的外观、体型、组合和已启用的转义。");
   ImGui.BeginDisabled(!listen&&reason!="");
   if(ImGui.Checkbox(wider&&!listen?"确认扩大并开启监听":"开启监听",ref listen)){
     cfg.LocalListen41=cfg.ListenByDefault=listen;cfg.ListenOffline41=listen&&cfg.Paused;
     if(listen){cfg.ConfirmedChannels.UnionWith(channels.Where(x=>Selected(x.kind)).Select(x=>x.kind.ToString()));Save();}
     else {ListenOff();Save();}
     tellStatus="";
   }
   ImGui.EndDisabled();
   if(wider&&listen&&reason==""&&ImGui.Button("确认新增频道并继续监听")){cfg.ConfirmedChannels.UnionWith(cfg.Channels);Save();}
   if(reason!="")Wrap(reason);
   if(!ImGui.CollapsingHeader($"监听频道 · 已选 {channels.Count(x=>Selected(x.kind))}/{channels.Length}###channelsFold"))return;
   if(ImGui.SmallButton("全选")){CancelSpeech();cfg.Channels=channels.Select(x=>x.kind.ToString()).ToHashSet();Save();}
   ImGui.SameLine();
   if(ImGui.SmallButton("全不选")){CancelSpeech();cfg.Channels.Clear();Save();}
   int columns=Math.Max(1,(int)(ImGui.GetContentRegionAvail().X/(ImGui.GetFontSize()*10)));
   if(ImGui.BeginTable("channels",Math.Min(columns,5))){
     foreach(var x in channels){
       ImGui.TableNextColumn();bool on=Selected(x.kind);
       if(ImGui.Checkbox(x.name,ref on)){
         CancelSpeech();if(on)cfg.Channels.Add(x.kind.ToString());else cfg.Channels.Remove(x.kind.ToString());Save();
       }
     }
     ImGui.EndTable();
   }
 }
 string denyInput="";
 void MapSwitch(){
   bool on=cfg.SameMap;
   if(ImGui.Checkbox("仅同地图可控制（同时共享角色与地图）",ref on)){
     cfg.SameMap=cfg.SendIdentity=on;CancelSpeech();ResetSession();Save();
   }
   if(on)Wrap("发言仅接受本机附近可见的角色；好友面板另需服务端核验。");
   if(on&&(!supportsMap||!cfg.SendIdentity))Wrap(!cfg.SendIdentity?"旧设置未同意共享，请关闭后重新开启。":"好友地图不可核验；发言只核对本地可见角色。");
 }
 void Safety(){
   var selected=SelectedPlayer();
   ImGui.BeginDisabled(selected==null);
   if(ImGui.Button("当前目标加入黑名单")){cfg.Denied.Add(selected);CancelSpeech();ResetSession();Save();}
   ImGui.EndDisabled();ImGui.SameLine();Wrap(selected??"请选中其他玩家");
   ImGui.InputTextWithHint("##deny","角色名@原始服务器名",ref denyInput,96);
   if(ImGui.Button("加入黑名单")){
     var a=denyInput.Split('@');
     if(a.Length==2&&Shortcut.Character(a[0],a[1]) is {} id){cfg.Denied.Add(id);denyInput="";CancelSpeech();ResetSession();Save();}
     else tellStatus="请填写角色名@原始服务器名";
   }
   if(cfg.Denied.Count>0)Wrap("无法核验角色的好友控制将被拒绝。");
   foreach(var id in cfg.Denied.ToArray())if(ImGui.SmallButton("移出黑名单 "+id)){cfg.Denied.Remove(id);ResetSession();Save();}
 }
 void AccessLists(){
   ScopePicker();
   if(ImGui.TreeNode("白名单")){
   try{
     if(cfg.Scope==TellScope.Whitelist){
       var selected=SelectedPlayer();
       ImGui.BeginDisabled(selected==null);
       if(ImGui.Button("添加当前目标"))AddPerson(selected);
       ImGui.EndDisabled();ImGui.SameLine();ImGui.TextUnformatted(selected??"请选中其他玩家");
       if(addStatus!="")Wrap(addStatus);
       if(ImGui.TreeNode("管理白名单 / 手动添加")){
         ImGui.InputTextWithHint("角色","角色名@原始服务器名",ref person,80);
         if(ImGui.Button("手动添加")){var parts=person.Split('@');AddPerson(parts.Length==2?Shortcut.Character(parts[0],parts[1]):null);}
         foreach(var who in cfg.TellList.ToArray()){
           ImGui.TextUnformatted(who);ImGui.SameLine();
           if(ImGui.Button("移除##"+who)){cfg.TellList.Remove(who);tell=null;addStatus="已移除："+who;Save();if(cfg.TellList.Count==0)CancelSpeech();}
         }
         ImGui.TreePop();
       }
     }else Wrap("当前范围不使用白名单；切换到白名单范围后可管理身份。");
   }finally{ImGui.TreePop();}
   }
   if(!ImGui.TreeNode("黑名单"))return;
   try{Safety();}finally{ImGui.TreePop();}
 }
}
