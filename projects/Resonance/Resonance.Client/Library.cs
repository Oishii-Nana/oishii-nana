using System.Linq;
using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 Dictionary<string,(string Id,string Summary)> variants=new(StringComparer.OrdinalIgnoreCase),staging=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<uint,Memo> active=new();
 void Publish(){
   (hits,building)=(building,hits);
   (variants,staging)=(staging,variants);
   var before=active.Values.Select(x=>x.Key()).ToHashSet();
   active.Clear();
   foreach(var (id,w) in hits){
     if(!variants.TryGetValue(w.Dir,out var v))continue;
     active[id]=new Memo{Action=id,Mod=ModKey(w.Dir),Source=w.Name,Variant=v.Id,Options=v.Summary};
   }
   lastResults=null;SnapshotEffects();
   if(!before.SetEquals(active.Values.Select(x=>x.Key())))InvalidateEffects();
 }
 static void Wrap(string text)=>ImGui.TextWrapped(text.Replace("%","%%"));
}
