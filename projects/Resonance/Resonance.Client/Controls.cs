using System;
using System.Linq;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using Dalamud.Game.ClientState.Conditions;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 readonly ICondition cond;

 bool Live=>open||listen||!cfg.Paused;
 bool Blocked=>!loaded||conflict||objects.LocalPlayer==null||cond[ConditionFlag.InCombat]||cond[ConditionFlag.BetweenAreas]||cond[ConditionFlag.BetweenAreas51]||cond[ConditionFlag.WatchingCutscene]||cond[ConditionFlag.WatchingCutscene78]||cond[ConditionFlag.OccupiedInCutSceneEvent];
 readonly Queue<string> journal=new();
 void Log(string text){if(journal.Count>=100)journal.Dequeue();journal.Enqueue(DateTime.Now.ToString("HH:mm:ss")+"   "+text);}
 bool LegacyHold=>cfg.ConfirmMask!=0||cfg.Manual.Count!=0;
 bool Interactive=>localServer&&Live&&loaded&&!conflict;
 void StartService(){
   if(conflict||LegacyHold)return;
   ResetSession();listen=cfg.LocalListen41??cfg.ListenByDefault;cfg.Offline=cfg.Paused=false;cfg.AutoSync=true;
   poll=DateTime.MinValue;sourceDue=0;netStatus="连接中";Save();
 }
 void Halt(){
   ResetSession();cfg.ListenOffline41=false;cfg.Paused=true;cfg.AutoSync=false;cfg.Offline=true;listen=false;netStatus="已关闭";result=remoteNote=tellStatus="";tell=null;queued=null;state=null;dirty=true;refs.Clear();revision="";
   if(running!=null)EndRoutine("紧急停止");
   Log("紧急停止 · 已停止监听、组合和好友连接");Save();
 }
 static readonly string[] kinds={"普通动作","Mod 动作","外观","体型","转义","组合"};
 int Mask=>cfg.Masks.GetValueOrDefault((int)cfg.Scope,63);
 bool PermitKind(int kind)=>Interaction.Permit(Mask,kind);
 bool EmoteAllowed(string command){
   var ids=PlayIds(command);
   if(ids.Length==0||IndexChanged||scan!=null||pending.Count>0)return false;
   if(PermitKind(0)&&PermitKind(1))return true;
   if(!Ready()||scan!=null||pending.Count>0||cache==null||errors>0)return false;
   if(issue!=""||items.ContainsValue(0))return false;
   return ids.All(id=>PermitKind(active.ContainsKey(id)||items.ContainsValue(id)?1:0));
 }
 bool AllowedTell(Incoming t){
   if(t.Chain!=null)return PermitKind(5)&&CurrentEffect("c"+t.Chain.Id)&&cfg.Routines.Contains(t.Chain);
   if(t.Design!=null)return PermitKind(t.Body?3:2);
   if(t.Rule!=null&&(!PermitKind(4)||!CurrentEffect(t.Rule)))return false;
   return emotes.ForPlayback(t.Command)==null?t.Rule!=null:EmoteAllowed(t.Command);
 }
 bool AllowedStep(Prepared p)=>p.Step.Kind switch {
   StepKind.Wait=>true,StepKind.Emote=>EmoteAllowed(p.Command),
   StepKind.Design=>PermitKind(2),StepKind.Body=>PermitKind(3),_=>false};
 void Limits(){
   Accent("当前范围可触发的项目");
   Wrap("仅限制发言控制，默认全选。组合逐步检查；好友共享开关不影响这里。");
   for(int i=0;i<kinds.Length;i++){
     if(i%3!=0)ImGui.SameLine();
     bool on=PermitKind(i);
     if(ImGui.Checkbox(kinds[i],ref on)){
       cfg.Masks[(int)cfg.Scope]=Mask^(1<<i);
       CancelSpeech();
       if(running is {Sender:not null,Link:null})EndRoutine("频道权限已改变");
       tellStatus="发言权限已更新";Save();
     }
   }
 }
 void Activity(){
   ImGui.Separator();Accent("本次会话 · 最近 100 条操作");
   foreach(var s in journal.Reverse())ImGui.TextUnformatted(s);
 }
}
