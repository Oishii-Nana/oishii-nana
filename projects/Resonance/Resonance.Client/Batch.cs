using System;
using System.Linq;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
namespace Resonance.Client;
public sealed partial class Plugin {
 void RecentList(){
   if(recentActions.Count==0)Wrap("暂无由共鸣播放的动作。");
   foreach(var id in recentActions.ToArray()){
     var r=rows.FirstOrDefault(x=>x.Id==id);
     if(sharedActions&&(!ActionShared()||!active.ContainsKey(id)||r==null||!CanDirect(r)))continue;
     if(r==null||onlyStars&&!cfg.Stars.Contains(id.ToString())||!(r.Name+" "+r.Cmd).Contains(search,StringComparison.OrdinalIgnoreCase))continue;
     if(hits.TryGetValue(id,out var hit))Wrap(hit.Name);
     ImGui.PushID(id.ToString());DirectBox(r);ImGui.SameLine();
     ImGui.BeginDisabled(Blocked||running!=null||queued!=null||Environment.TickCount64<nextPlay);
     if(ImGui.SmallButton("播放##recent"+id))PlayGameEmote(r.Cmd,r.Name,out playNote);
     ImGui.EndDisabled();ImGui.SameLine();ImGui.TextUnformatted(r.Name+"  "+r.Cmd);ImGui.PopID();
   }
 }
}
