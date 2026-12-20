using System.Linq;
using Dalamud.Bindings.ImGui;
namespace Resonance.Client;
public sealed partial class Plugin {
 string QuickKey(Peer p,Card c)=>"quick|"+cfg.Endpoint+"|"+p.link+"|"+c.id;
 void PeerButton(Peer p,Card c,string text,bool compactButton=false){
   bool incompatible=p.compat is not (0 or 38);
   bool disabled=incompatible||p.busy==true||Blocked||UserBusy||p.pending!=null||string.IsNullOrEmpty(c.@ref);
   ImGui.BeginDisabled(disabled);
   bool left=compactButton?ImGui.SmallButton(text):ImGui.Button(text);
   bool design=c.id.StartsWith("d",System.StringComparison.Ordinal);
   bool right=design&&!disabled&&ImGui.IsItemClicked(ImGuiMouseButton.Right);
   if(ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)){
     if(incompatible)ImGui.SetTooltip("双方指令协议不同步，可查看此项，请更新后再执行。");
     else if(p.busy==true)ImGui.SetTooltip("对方目前忙碌，暂时不能执行。");
     else if(design)ImGui.SetTooltip(p.gear43?"左键：应用完整 gla 预设\n右键：仅应用装备":"左键：应用完整 gla 预设\n右键：版本未同步，对方或服务尚不支持仅装备。");
     else if(c.id.StartsWith("b",System.StringComparison.Ordinal)&&(!System.Version.TryParse(p.version,out var v)||v<new System.Version(0,1,43,0)))ImGui.SetTooltip("对方版本较旧或未知，切换 c+ 可能仍使用临时覆盖。");
   }
   ImGui.EndDisabled();
   if(disabled)return;
   if(right){
     if(!p.gear43){result="仅装备需要双方和配对服务支持新版";return;}
     Submit("askGear",p.uid,c.id,c.@ref);
   }else if(left)Submit("ask",p.uid,c.id,c.@ref);
 }
 void QuickBar(Peer p,Card[] cards){
   var quick=cards.Where(c=>cfg.Favorites.Contains(QuickKey(p,c))).ToArray();
   if(quick.Length==0)return;
   Accent("常用操作");
   foreach(var c in quick){
     PeerButton(p,c,c.name.Replace("#","＃")+"###quick"+c.id,true);
   }
   ImGui.Separator();
 }
}
