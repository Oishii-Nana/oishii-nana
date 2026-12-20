using System.Collections.Generic;
using System;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {

 bool DirectIds(ushort[] ids){
   foreach(var id in ids)if(cfg.DisabledActions.Contains(id))return false;
   return true;
 }
 bool CanDirect(ActionRow row)=>row.Cmd.Length>0&&!cfg.DisabledActions.Contains(row.Id)
   &&(cfg.DisabledActions.Count==0||DirectIds(PlayIds(row.Cmd)));
 void DirectBox(ActionRow row){
   bool enabled=!cfg.DisabledActions.Contains(row.Id);
   if(ImGui.Checkbox("好友指挥",ref enabled)){
     if(enabled)cfg.DisabledActions.Remove(row.Id);
     else{
       cfg.DisabledActions.Add(row.Id);
       refs.Clear();
       if(running?.Link!=null&&!RoutineDirect(running.Source))EndRoutine("已停止好友组合：动作指挥关闭");
     }
     dirty=true;Save();
   }
   if(ImGui.IsItemHovered())ImGui.SetTooltip(row.Cmd.Length==0?"无独立口令，不能单独指挥":enabled&&!CanDirect(row)?"同一口令有其他动作已关闭，暂不开放":"关闭后从好友面板隐藏，也不能由好友面板的组合或转义调用。不影响发言控制和本地播放。");
 }
 bool RoutineDirect(Routine r){
   if(cfg.DisabledActions.Count==0)return true;
   try{
     foreach(var step in Routine.Parse(r.Steps))
       if(step.Kind==StepKind.Emote&&(emotes.Find(step.Value) is not {} e||!DirectIds(PlayIds(e.Command))))return false;
     return true;
   }catch(FormatException){return false;}
 }
 void AccessBox(StepKind kind,Guid id){
   bool enabled=cfg.Access.Allows(kind,id);
   if(ImGui.Checkbox("好友共享",ref enabled)){
     var set=kind==StepKind.Design?cfg.Access.Designs:cfg.Access.Bodies;
     if(enabled)set.Add(id);
     else{
       set.Remove(id);refs.Clear();
       if(running is {Link:not null} run&&run.Plan.Any(x=>x.Step.Kind==kind&&x.Id==id))
         EndRoutine("已撤销项目授权，停止组合");
     }
     dirty=true;Save();
   }
   ImGui.SameLine();
 }
}
