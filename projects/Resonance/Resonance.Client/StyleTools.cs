using System;
using Dalamud.Bindings.ImGui;
namespace Resonance.Client;
public sealed partial class Plugin {
 bool favoriteDesigns,favoriteBodies;
 void Favorite(string k){
   var on=cfg.Favorites.Contains(k);
   if(ImGui.SmallButton(on?"★":"☆")){
     if(on)cfg.Favorites.Remove(k);else cfg.Favorites.Add(k);Save();
   }
 }
 void StyleBar(){Segments(new[]{"gla预设","c+预设"},sub[3]);SharedSwitch();}
}
