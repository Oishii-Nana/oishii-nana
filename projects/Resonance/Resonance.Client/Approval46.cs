using System;
using System.Linq;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;

namespace Resonance.Client;
public sealed partial class Plugin {
 // Store only explicit exceptions. A new pair link never inherits an old exception.
 bool NeedsApproval46(Peer f)=>string.IsNullOrEmpty(f.link)||!cfg.DirectLinks46.Contains(ModScope(f));
 sealed class Approval46(string link,Ask request,long until,State seen,string title,string name){
   public readonly string Link=link,Title=title,Name=name;
   public readonly long Until=until;
   public State Seen=seen;
   public bool? Answer;
   public bool Sent;
   public bool Matches(Ask q)=>request.ticket==q.ticket&&request.from==q.from&&request.id==q.id&&request.@ref==q.@ref&&request.gear43==q.gear43;
 }
 Approval46 approval46;
 string RequestName46(Ask q){
   string title=null;
   if(uint.TryParse(q.id,out var id))title=rows.FirstOrDefault(x=>x.Id==id)?.Name;
   else if(q.id.StartsWith("s"))title=cfg.Shortcuts.FirstOrDefault(x=>x.Id==q.id)?.Name;
   else if(q.id.StartsWith("c"))title=cfg.Routines.FirstOrDefault(x=>"c"+x.Id==q.id)?.Name;
   else if(q.id.Length==33&&Guid.TryParseExact(q.id[1..],"N",out var key))
     title=(q.id[0]=='d'?designs:bodies).GetValueOrDefault(key);
   var kind=q.gear43?"gla · 仅装备":PeerCategoryPolicy.Category(q.id);
   return kind+"  /  "+(string.IsNullOrWhiteSpace(title)?q.id:title);
 }
 void DrawApproval46(){
   if(approval46 is not {} a)return;
   if(!Interactive||discard||leaving||state?.requests.Length is not >0||!a.Matches(state.requests[0])){
     approval46=null;return;
   }
   long left=a.Until-Environment.TickCount64;
   if(Blocked){a.Answer=false;return;}
   if(left<=0||a.Answer!=null)return;
   using var theme=new VioletTheme();
   ImGui.SetNextWindowSize(new System.Numerics.Vector2(ImGui.GetFontSize()*20,0),ImGuiCond.Always);
   bool visible=ImGui.Begin("共鸣 · 好友指令###ResonanceApproval46",ImGuiWindowFlags.AlwaysAutoResize|ImGuiWindowFlags.NoCollapse|ImGuiWindowFlags.NoFocusOnAppearing);
   try{
     if(!visible)return;
     Wrap(a.Title+" 请求执行：");
     Wrap(a.Name);
     ImGui.PushID(state.requests[0].ticket);
     if(ImGui.Button("允许一次"))a.Answer=true;
     ImGui.SameLine();
     if(ImGui.Button("拒绝"))a.Answer=false;
     ImGui.SameLine();ImGui.TextDisabled(((left+999)/1000)+" 秒");
     ImGui.PopID();
   }finally{ImGui.End();}
 }
}
