using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 record Prepared(RoutineStep Step,Guid Id,string Command);
 record Session(Routine Source,string Sender,ulong Player,Queue<Prepared> Plan,string Link,uint World);
 Session running;
 long due;
 string runStatus="",routineEdit="",routineRemove="",routineName="",routineSteps="";
 bool shareRoutine;
 Queue<Prepared> PrepareRoutine(string text,bool remote=false){
   var steps=Routine.Parse(text);
   if(steps.Any(x=>x.Kind==StepKind.Design)&&RefreshDesigns()<0)throw new FormatException(lookStatus);
   if(steps.Any(x=>x.Kind==StepKind.Body)&&RefreshBodies()<0)throw new FormatException(bodyStatus);
   var plan=new Queue<Prepared>();
   foreach(var s in steps){
     Guid id=Guid.Empty;string command="";
     if(s.Kind==StepKind.Emote){
       var entry=emotes.Find(s.Value);
       if(entry==null||PlayIds(entry.Command).Length==0)throw new FormatException("无法确定动作："+s.Value);
       command=entry.Command;
     }else if(s.Kind!=StepKind.Wait){
       id=DesignKeys.Resolve(s.Kind==StepKind.Design?designs:bodies,s.Value);
       if(remote&&!cfg.Access.Allows(s.Kind,id))throw new FormatException("步骤未授权或不可用："+s.Value);
       if(id==Guid.Empty)throw new FormatException("名称不存在或重复："+s.Value);
     }
     plan.Enqueue(new(s,id,command));
   }
   return plan;
 }
 void EndRoutine(string message){
   if(running?.Sender!=null)tellStatus=message;
   running=null;runStatus=message;Log(message);
 }
 void StartRoutine(Routine r,string sender,string link=null,uint world=0){
   if(r.Duo)return;
   if(running!=null||queued!=null){runStatus="已有请求正在执行";return;}
   if(objects.LocalPlayer is not {} p||!Live||Blocked||(cfg.Paused&&(sender==null||link!=null))){runStatus="请登录角色并点击启动";return;}
   try{
     var plan=PrepareRoutine(r.Steps,link!=null);
     if(sender!=null&&link==null&&(!PermitKind(5)||!plan.All(AllowedStep))){tellStatus="组合含未允许的步骤";return;}
     Log("开始组合 · "+r.Name);totalSteps=plan.Count;
     running=new(r,sender,p.GameObjectId,plan,link,world);
     due=Environment.TickCount64;
     runStatus="准备执行："+r.Name;
   }catch(Exception e){runStatus=e is FormatException?e.Message:"检查失败："+e.GetType().Name;}
   if(sender!=null)tellStatus=runStatus;
 }
 void RoutineTick(){
   if(running is not {} run)return;
   var r=run.Source;
   if(!Live||Blocked||(cfg.Paused&&(run.Sender==null||run.Link!=null))||objects.LocalPlayer?.GameObjectId!=run.Player||!cfg.Routines.Contains(r)){EndRoutine("角色或互动状态变化");return;}
   var now=Environment.TickCount64;
   if(run.Link!=null&&(state==null||!localServer||Account.Muted.Contains(run.Link)||!state.friends.Any(f=>f.online&&f.link==run.Link))){EndRoutine("好友不可用");return;}
   if(now<due)return;
   if(
      run.Sender!=null&&(!CurrentEffect("c"+r.Id)||(run.Link==null?(!ListeningActive||!MayTell(run.Sender,run.World)||!PermitKind(5)):!PeerRoutineAllowed(run.Link,r))||run.Link!=null&&run.Plan.Any(x=>!cfg.Access.Allows(x.Step.Kind,x.Id)))){
     EndRoutine("已停止：角色、窗口或授权发生变化");return;
   }
   if(now-due>3000){EndRoutine("执行超时，已停止");return;}
   try{
     if(run.Sender!=null&&run.Link==null&&!AllowedStep(run.Plan.Peek())){EndRoutine("当前范围不允许此步骤");return;}
     var available=run.Plan.Peek().Step.Kind switch{
       StepKind.Emote=>nextPlay,StepKind.Design=>nextLook,StepKind.Body=>nextBody,_=>0L
     };
     if(now<available){due=available;return;}
     var item=run.Plan.Dequeue();
     var s=item.Step;
     if(s.Kind==StepKind.Wait){
       due=now+s.Seconds*1000L;runStatus=r.Name+" · 等待 "+s.Seconds+" 秒";return;
     }
     if(s.Kind==StepKind.Design){
       if(!WearDesign(item.Id)){EndRoutine("组合停止："+lookStatus);return;}
       nextLook=now+2000;
     }else if(s.Kind==StepKind.Body){
       if(!(run.Link!=null?SwitchPeerBody(item.Id):WearBody(item.Id))){EndRoutine("组合停止："+bodyStatus);return;}
       nextBody=now+2000;
     }else if(!PlayGameEmote(item.Command,s.Value,out var error)){EndRoutine("组合停止："+error);return;}
     if(run.Plan.Count==0){EndRoutine("已完成："+r.Name);return;}
     runStatus=r.Name+" · 已应用 "+s.Value+"，剩余 "+run.Plan.Count+" 步";
     due=now+(run.Plan.Peek().Step.Kind==StepKind.Wait?0:s.Kind==StepKind.Emote?1200:2000);
   }catch(Exception e){EndRoutine("组合停止："+e.GetType().Name);}
 }
 void RoutineBanner(){
   if(running==null)return;
   int done=totalSteps-running.Plan.Count;
   ImGui.ProgressBar((float)done/Math.Max(1,totalSteps),new System.Numerics.Vector2(-1,18),done+" / "+totalSteps);
   if(ImGui.Button("停止组合"))EndRoutine("已手动停止");
   ImGui.SameLine();ImGui.TextUnformatted(runStatus);
 }
 void ClearRoutine(){
   routineName=routineSteps=routineEdit=routineRemove="";
   shareRoutine=false;routineEditor=false;stepSearch="";stepKind=0;dragIndex=-1;
 }
 void SaveRoutine(bool save){
   try{
     var name=routineName.Trim();
     if(name==""||name.Length>48||name.Any(char.IsControl))throw new FormatException("请填写 1～48 字的名称");
     if(cfg.Routines.Any(r=>!r.Duo&&r.Id!=routineEdit&&EmoteLookup.Clean(r.Name).Equals(EmoteLookup.Clean(name),StringComparison.OrdinalIgnoreCase)))
       throw new FormatException("已有同名条目");
     var n=PrepareRoutine(routineSteps).Count;
     if(!save){runStatus="检查通过 · 共 "+n+" 步，未实际播放";return;}
     var r=new Routine{Name=name,Steps=routineSteps.Trim(),Shared=shareRoutine};
     int i=cfg.Routines.FindIndex(x=>x.Id==routineEdit);
     if(i>=0){r.Id=cfg.Routines[i].Id;cfg.Routines[i]=r;foreach(var k in refs.Keys.Where(k=>k.EndsWith(":c"+r.Id,StringComparison.Ordinal)).ToArray())refs.Remove(k);}
     else if(cfg.Routines.Count<64)cfg.Routines.Add(r);
     else throw new FormatException("最多保存 64 条");
     SnapshotEffects();dirty=true;Save();ClearRoutine();routineSearch="";runStatus="已保存："+name;
   }catch(Exception ex){runStatus=ex.Message;}
 }
 bool routineEditor;
 string routineSearch="";
 void RoutineTab(){
   if(page!="组合")return;
   if(!designsLoaded)RefreshDesigns();
   if(!bodyLoaded)RefreshBodies();
   if(routineEditor){
     Accent(routineEdit==""?"新建组合":"编辑组合");
     ImGui.InputTextWithHint("##routine","组合名称",ref routineName,193);

     Wrap("好友可用范围由好友权限和各步骤的共享设置决定。");
     StepEditor();
     if(ImGui.Button("保存组合"))SaveRoutine(true);
     ImGui.SameLine();if(ImGui.Button("检查步骤"))SaveRoutine(false);
     ImGui.SameLine();if(ImGui.Button("取消")){ClearRoutine();runStatus="";}
     if(runStatus!="")Wrap(runStatus);
     return;
   }
   if(ImGui.Button("新建组合")){ClearRoutine();routineEditor=true;runStatus="";return;}
   ImGui.SameLine();ImGui.SetNextItemWidth(-1);
   ImGui.InputTextWithHint("##findRoutine","搜索组合名称",ref routineSearch,193);
   if(runStatus!="")Wrap(runStatus);
   int shown=0;
   foreach(var r in cfg.Routines.Where(x=>!x.Duo&&x.Name.Contains(routineSearch,StringComparison.OrdinalIgnoreCase)).ToArray()){
       shown++;
       ImGui.PushID(r.Id);
       ImGui.Separator();
       Accent(r.Name);
       Wrap(string.Join(" → ",r.Steps.Split(new[]{';','；'},StringSplitOptions.TrimEntries).Select(Describe)));
       if(!cfg.Access.PublishRoutine(r,designs,bodies,true))Wrap("包含未共享或不可用的 gla / c+，好友面板不可调用。");
       else if(!RoutineDirect(r))Wrap("包含已关闭好友指挥的动作，对好友隐藏。");
       if(!CurrentEffect("c"+r.Id))Wrap("来源未就绪或已变更，核对后编辑保存。");

       ImGui.BeginDisabled(running!=null||queued!=null||Blocked||cfg.Paused);
       if(ImGui.Button("本地执行"))StartRoutine(r,null);
       ImGui.EndDisabled();
       ImGui.SameLine();
       if(ImGui.Button("复制口令")){
         if(!EmoteLookup.ValidPrefix(cfg.TellPrefix))runStatus="请先保存频道关键词";
         else{ImGui.SetClipboardText(cfg.TellPrefix+" "+r.Kind+" "+r.Name);runStatus="已复制发言口令";}
       }
       ImGui.SameLine();
       if(ImGui.Button("编辑")){
         ClearRoutine();routineEditor=true;routineEdit=r.Id;routineName=r.Name;routineSteps=r.Steps;shareRoutine=r.Shared;
         runStatus="编辑中："+r.Name;
       }
       ImGui.SameLine();
       if(ImGui.Button(routineRemove==r.Id?"确认删除":"删除")){
         if(routineRemove==r.Id){cfg.Routines.Remove(r);if(routineEdit==r.Id)ClearRoutine();dirty=true;Save();}
         else routineRemove=r.Id;
       }
       ImGui.PopID();
   }
   if(shown==0)Wrap(routineSearch==""?"还没有组合。点击新建组合，依次选择动作、gla、c+ 或等待。":"没有匹配的组合。");
 }
}
