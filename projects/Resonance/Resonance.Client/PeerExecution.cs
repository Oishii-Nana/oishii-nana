using System;
using System.Linq;
using System.Collections.Generic;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 string remoteNote="";
 long noteUntil;
 readonly Dictionary<string,long> consumed=new();
 bool PeerRoutineAllowed(string link,Routine r){
   var f=state?.friends.FirstOrDefault(x=>x.link==link&&x.online);
   return f!=null&&PeerOK(f)&&PeerCategoryAllowed(f,"组合")&&CurrentEffect("c"+r.Id)&&localServer&&!Account.Muted.Contains(link)
     &&cfg.Access.PublishRoutine(r,designs,bodies,true)&&PeerDependency(f,"c"+r.Id);
 }
 void ProcessPeerRequest(){
   if(!Live||cfg.Paused||!localServer||call!=null||state?.requests.Length is not >0)return;
   var q=state.requests[0];
   var now=Environment.TickCount64;
   bool otherDirect=false;
   if(approval46 is {} waiting){
     if(!waiting.Matches(q))approval46=null;
     else if(waiting.Answer==null&&ReferenceEquals(waiting.Seen,state)&&now<waiting.Until&&!Blocked&&!dirty&&running==null&&queued==null)return;
   }
   // A manual request must not hold up another friend's direct controls.
   if(approval46 is {Answer:null}&&state.requests.Length>1&&!Blocked&&!dirty){
     for(int i=1;i<state.requests.Length;i++){
       var candidate=state.requests[i];
       var sender=state.friends.FirstOrDefault(x=>x.uid==candidate.from);
       if(sender==null||NeedsApproval46(sender))continue;
       q=candidate;otherDirect=true;break;
     }
   }
   if(now-receivedBase>=q.ms||(!otherDirect&&approval46 is {} expired&&now>=expired.Until)){
     if(!otherDirect)approval46=null;
     revision="";Send();return;
   }
   foreach(var k in consumed.Where(x=>x.Value<=now).Select(x=>x.Key).ToArray())consumed.Remove(k);
   bool declined=false,ok=false;string label=Blocked?"战斗、读图或过场":"项目已失效或未授权";
   try{
     var f=state.friends.FirstOrDefault(x=>x.uid==q.from&&x.online);
     if(!Blocked&&f!=null&&PeerOK(f)&&!Account.Muted.Contains(f.link)&&objects.LocalPlayer!=null&&
        now-receivedBase<q.ms&&q.ms<=30000&&!string.IsNullOrEmpty(q.ticket)&&!string.IsNullOrEmpty(q.@ref)&&
        !consumed.ContainsKey(q.ticket)&&running==null&&queued==null){
       var currentKey=q.id;
       if(uint.TryParse(q.id,out var actionId))currentKey=active.TryGetValue(actionId,out var slot)?slot.Key():"";
       if(!refs.TryGetValue(f.link+":"+currentKey,out var issued)||issued!=q.@ref)label="授权已失效";
       else{
         if(!PeerCategoryAllowed(f,PeerCategoryPolicy.Category(q.id)))label="类别已关闭";
         else if(NeedsApproval46(f)){
           if(approval46==null){
             approval46=new(f.link,q,receivedBase+q.ms,state,FriendTitle(f),RequestName46(q));
             return;
           }
           var gate=approval46;
           if(gate.Link!=f.link||now>=gate.Until)label="请求已失效";
           else if(gate.Answer==false){declined=true;label="已拒绝";}
           else if(gate.Answer==null){gate.Seen=state;return;}
           else if(!gate.Sent){gate.Seen=state;gate.Sent=true;Send();return;}
           else if(ReferenceEquals(gate.Seen,state)){poll=DateTime.MinValue;return;}
           else if(gate.Name!=RequestName46(q))label="项目已变更";
           else{consumed[q.ticket]=now+60000;ok=ExecutePeer(f,q,out label);}
         }
         else if(!otherDirect&&approval46!=null)label="确认设置已改变";
         else{consumed[q.ticket]=now+60000;ok=ExecutePeer(f,q,out label);}
       }
     }
   }catch{label="执行失败";}
   if(!otherDirect)approval46=null;
   if(!string.IsNullOrEmpty(q.ticket))consumed[q.ticket]=now+60000;
   remoteNote=q.from+"  ·  "+(ok?"已响应：":"未执行：")+label;
   Log(remoteNote);noteUntil=now+6000;
   Send("dismiss",q.from,q.ticket,outcome:ok?"started":declined?"declined":"failed");
 }
 bool ExecutePeer(Peer f,Ask q,out string label){
   label="项目不可用";
   if(q.gear43&&!q.id.StartsWith("d",StringComparison.Ordinal))return false;
   var now=Environment.TickCount64;
   bool Permit(string key,bool catalog=false)=>refs.TryGetValue(f.link+":"+key,out var n)&&n==q.@ref&&PeerCategoryAllowed(f,PeerCategoryPolicy.Category(key));
   if(uint.TryParse(q.id,out var id)){
     if(!ActionReady()||!active.TryGetValue(id,out var m)||!Permit(m.Key())||now<nextPlay)return false;
     var row=rows.FirstOrDefault(x=>x.Id==id);
     return row!=null&&CanDirect(row)&&PlayGameEmote(row.Cmd,row.Name,out label);
   }
   if(("sc".Contains(q.id[0])&&!CurrentEffect(q.id))||!PeerDependency(f,q.id)||!Permit(q.id,!q.id.StartsWith("s",StringComparison.Ordinal)))return false;
   if(q.id.StartsWith("s",StringComparison.Ordinal)){
     var rule=cfg.Shortcuts.FirstOrDefault(x=>x.Enabled&&x.Id==q.id);
       return rule!=null&&PeerCategoryAllowed(f,"转义")&&now>=nextPlay&&PeerCommand(f,rule.Command)&&PlayGameEmote(rule.Command,rule.Name,out label);
   }
   if(q.id.Length!=33||!Guid.TryParseExact(q.id.Substring(1),"N",out var key))return false;
   switch(q.id[0]){
     case 'd':
       if(!PeerCategoryAllowed(f,"gla")||!cfg.Access.Allows(StepKind.Design,key)||now<nextLook||RefreshDesigns()<0)return false;
       nextLook=now+2000;var applied=WearDesign(key,q.gear43);label=lookStatus;return applied;
     case 'b':
       if(!PeerCategoryAllowed(f,"c+")||!cfg.Access.Allows(StepKind.Body,key)||now<nextBody||RefreshBodies()<0)return false;
       nextBody=now+2000;var worn=SwitchPeerBody(key);label=bodyStatus;return worn;
     case 'c':
       var r=cfg.Routines.FirstOrDefault(x=>"c"+x.Id==q.id);
       if(r==null||!PeerRoutineAllowed(f.link,r))return false;
       StartRoutine(r,f.uid,f.link);label=runStatus;return running?.Source==r;
     default:return false;
   }
 }
}
