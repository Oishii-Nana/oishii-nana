using System;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 string page="好友",playNote="",stepSearch="";
 bool compact,onlyRecent;
 readonly List<uint> recentActions=new();
 void RecentAction(uint id){recentActions.Remove(id);recentActions.Insert(0,id);if(recentActions.Count>30)recentActions.RemoveAt(30);}
 static readonly string[] pages={"好友","发言控制","动作库","外观与体型","指令","工具"};
 static readonly string[][] sub={new[]{"好友"},new[]{"发言控制"},new[]{"动作库"},new[]{"外观","体型"},new[]{"组合","转义指令"},new[]{"服务器","操作记录","Mod 排除"}};
 int section;
 string[] last=sub.Select(a=>a[0]).ToArray();
 void Segments(string[] labels,string[] values){
   float gap=ImGui.GetStyle().ItemSpacing.X;
   float w=(ImGui.GetContentRegionAvail().X-gap*(labels.Length-1))/labels.Length;
   bool stack=labels.Any(x=>ImGui.CalcTextSize("● "+x).X+ImGui.GetStyle().FramePadding.X*2>w);
   ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding,8f);
   for(int i=0;i<labels.Length;i++){
     if(i>0&&!stack)ImGui.SameLine();
     bool on=page==values[i];
     ImGui.PushStyleColor(ImGuiCol.Button,on?new Vector4(.43f,.23f,.7f,1):new Vector4(.09f,.075f,.13f,1));
     if(ImGui.Button((on?"● ":"")+labels[i]+"###segment"+i,new Vector2(stack?-1:w,ImGui.GetFrameHeight()+6)))page=last[section]=values[i];
     ImGui.PopStyleColor();
   }
   ImGui.PopStyleVar();
 }
 void Navigation(){
   var small=compact||ImGui.GetContentRegionAvail().X<630;
   if(!small)ImGui.BeginChild("sidebar",new Vector2(Math.Max(134,ImGui.GetFontSize()*7),0),true);
   else ImGui.SetNextItemWidth(-1);
   if(!small||ImGui.BeginCombo("##nav",pages[section])){
     if(!small){Accent("R  /  共鸣");ImGui.Separator();}
     for(int i=0;i<pages.Length;i++)
       if(ImGui.Selectable(pages[i],section==i,ImGuiSelectableFlags.None,new Vector2(0,ImGui.GetTextLineHeight()+12))){section=i;page=last[i];}
     if(small)ImGui.EndCombo();else{ImGui.EndChild();ImGui.SameLine();}
   }
 }
 int totalSteps,dragIndex=-1,stepKind,waitSeconds=2;
 static readonly string[] types={"动作","gla","c+","等待"};
 string Describe(string token){
   if(DesignKeys.Parse(token,out var d))return "gla · "+Display(designs,d);
   if(DesignKeys.ParseBody(token,out var b))return "c+ · "+Display(bodies,b);
   return token;
 }
 static string Display(Dictionary<Guid,string> map,string key)=>key.StartsWith("#")&&Guid.TryParse(key[1..],out var id)?map.GetValueOrDefault(id,key):key;
 void AppendStep(string token){
   if(token.IndexOfAny(new[]{';','；'})>=0){runStatus="步骤名称不能包含分号";return;}
   var next=routineSteps.Length==0?token:routineSteps+"；"+token;
   if(next.Length>1024||next.Count(c=>c==';'||c=='；')>=12){runStatus="最多 12 步，1024 字";return;}
   routineSteps=next;runStatus="";
 }
 void StepEditor(){

   for(int i=0;i<types.Length;i++){
     if(i!=0)ImGui.SameLine();
     if(ImGui.RadioButton(types[i],stepKind==i)){stepKind=i;stepSearch="";}
   }
   if(stepKind==3){
     ImGui.SliderInt("秒",ref waitSeconds,1,15);ImGui.SameLine();
     if(ImGui.Button("加入等待"))AppendStep("等待 "+waitSeconds);
   }else{
     ImGui.InputTextWithHint("##filterSteps","搜索后点击下方条目加入",ref stepSearch,96);
     ImGui.SameLine();if(ImGui.SmallButton("刷新列表")){RefreshDesigns();RefreshBodies();}
     ImGui.BeginChild("choices",new Vector2(0,123),true);
     try{
       int count=0;
       if(stepKind==0){
         foreach(var r in rows.Where(x=>x.Cmd!=""&&(x.Name+" "+x.Cmd+" "+hits.GetValueOrDefault(x.Id)?.Name).Contains(stepSearch,StringComparison.OrdinalIgnoreCase))){
           var mod=hits.TryGetValue(r.Id,out var hit)?hit.Name.Replace("#","＃")+" · ":"";
           if(ImGui.Selectable(mod+r.Name+"   "+r.Cmd+"###em"+r.Id))AppendStep("动作 "+(emotes.Find(r.Name)?.Command==r.Cmd?r.Name:r.Cmd));
           count++;
         }
       }else foreach(var x in (stepKind==1?designs:bodies).Where(x=>x.Value.Contains(stepSearch,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x.Value)){
         if(ImGui.Selectable(x.Value.Replace("#","＃")+"  ·  "+x.Key.ToString("N")[..6]+"###"+x.Key))AppendStep(types[stepKind]+" #"+x.Key.ToString("N"));
         count++;
       }
       if(count==0)Wrap("无匹配项，请检查搜索词或刷新来源。");
     }finally{ImGui.EndChild();}
   }
   if(routineSteps==""){if(ImGui.SmallButton("填入示例")){routineSteps="挥手；等待 3；挥手";if(routineName=="")routineName="问好";}}
   if(routineSteps!=""){
     var list=routineSteps.Split(new[]{';','；'},StringSplitOptions.TrimEntries).ToList();
     Accent("已选步骤  "+list.Count+" / 12");
     int dest=-1,remove=-1;
     for(int i=0;i<list.Count;i++){
       ImGui.PushID(i);
       ImGui.BeginDisabled(i==0);if(ImGui.SmallButton("上移"))routineSteps=Interaction.Move(routineSteps,i,i-1);ImGui.EndDisabled();
       ImGui.SameLine();ImGui.BeginDisabled(i+1==list.Count);if(ImGui.SmallButton("下移"))routineSteps=Interaction.Move(routineSteps,i,i+1);ImGui.EndDisabled();
       ImGui.SameLine();if(ImGui.SmallButton("移除"))remove=i;
       ImGui.SameLine();
       ImGui.Selectable((i+1).ToString("00")+"   "+Describe(list[i]).Replace("#","＃")+"###step",i==dragIndex);
       if(ImGui.IsItemHovered())ImGui.SetTooltip(Describe(list[i]).Replace("%","%%"));
       if(ImGui.IsItemActivated())dragIndex=i;
       if(dragIndex>=0&&ImGui.IsMouseHoveringRect(ImGui.GetItemRectMin(),ImGui.GetItemRectMax()))dest=i;
       ImGui.PopID();
     }
     if(remove>=0){list.RemoveAt(remove);routineSteps=string.Join("；",list);}
     else if(ImGui.IsMouseReleased(ImGuiMouseButton.Left)&&dest>=0)routineSteps=Interaction.Move(routineSteps,dragIndex,dest);
     if(!ImGui.IsMouseDown(ImGuiMouseButton.Left))dragIndex=-1;
     ImGui.TextDisabled("按住步骤拖动排序 · 最后一步不能是等待");
   }
   if(ImGui.TreeNode("文本编辑")){ImGui.InputText("执行步骤",ref routineSteps,4096);ImGui.TreePop();}
 }
}
