using System.Numerics;
using Dalamud.Bindings.ImGui;
namespace Resonance.Client;

internal readonly ref struct VioletTheme {
 public VioletTheme(){
   ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding,13f);
   ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize,1.5f);
   ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding,10f);
   ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize,1f);
   ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding,6f);
   ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding,9f);
   ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding,6f);
   ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding,8f);
   ImGui.PushStyleVar(ImGuiStyleVar.TabRounding,6f);
   ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding,new Vector2(15,13));
   ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,new Vector2(10,6));
   ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,new Vector2(9,8));
   Color(ImGuiCol.WindowBg,0x0B0A10);
   Color(ImGuiCol.ChildBg,0x121019);
   Color(ImGuiCol.PopupBg,0x181421);
   Color(ImGuiCol.TitleBg,0x191426);
   Color(ImGuiCol.TitleBgActive,0x261A3C);
   Color(ImGuiCol.TitleBgCollapsed,0x191426);
   Color(ImGuiCol.Text,0xF3EFFC);
   Color(ImGuiCol.TextDisabled,0xADA5BF);
   Color(ImGuiCol.Border,0x9567DF);
   Color(ImGuiCol.BorderShadow,0x000000);
   Color(ImGuiCol.FrameBg,0x211C30);
   Color(ImGuiCol.FrameBgHovered,0x36294F);
   Color(ImGuiCol.FrameBgActive,0x453268);
   Color(ImGuiCol.Button,0x382755);
   Color(ImGuiCol.ButtonHovered,0x56358B);
   Color(ImGuiCol.ButtonActive,0x7142B5);
   Color(ImGuiCol.Header,0x402C66);
   Color(ImGuiCol.HeaderHovered,0x51337E);
   Color(ImGuiCol.HeaderActive,0x653D9F);
   Color(ImGuiCol.CheckMark,0xD6B7FF);
   Color(ImGuiCol.Separator,0x45325E);
   Color(ImGuiCol.Tab,0x1D172B);
   Color(ImGuiCol.TabHovered,0x51347E);
   Color(ImGuiCol.TabActive,0x492D77);
   Color(ImGuiCol.SliderGrab,0xA079EA);
   Color(ImGuiCol.SliderGrabActive,0xCDAFFF);
   Color(ImGuiCol.ScrollbarBg,0x100D18);
   Color(ImGuiCol.ScrollbarGrab,0x48395F);
   Color(ImGuiCol.ScrollbarGrabHovered,0x725298);
   Color(ImGuiCol.ScrollbarGrabActive,0x9770D3);
   Color(ImGuiCol.TextSelectedBg,0x543788);
   Color(ImGuiCol.ResizeGrip,0x523D73);
   Color(ImGuiCol.ResizeGripHovered,0x9368D9);
   Color(ImGuiCol.ResizeGripActive,0xBD9AFF);
 }
 static void Color(ImGuiCol slot,int rgb)=>ImGui.PushStyleColor(slot,
   new Vector4((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,1f));
 public void Dispose(){
   ImGui.PopStyleColor(34);
   ImGui.PopStyleVar(12);
 }
}
