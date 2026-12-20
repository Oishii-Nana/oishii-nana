using System;
using System.Linq;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 bool PeerCommand(Peer peer,string command,bool? ready=null){
   var ids=PlayIds(command);
   if(ids.Length==0||!DirectIds(ids)||!(ready??ActionReady())||items.ContainsValue(0))return false;
   foreach(var i in ids){
     if(active.ContainsKey(i)){if(!PeerCategoryAllowed(peer,"动作"))return false;}
     else if(items.ContainsValue(i))return false;
   }
   return true;
 }
 bool PeerDependency(Peer peer,string id,bool? ready=null){
   if(id.StartsWith("s"))return PeerCategoryAllowed(peer,"转义")&&cfg.Shortcuts.Any(r=>r.Id==id&&r.Enabled&&PeerCommand(peer,r.Command,ready));
   if(!id.StartsWith("c"))return true;
   var r=cfg.Routines.FirstOrDefault(x=>"c"+x.Id==id);
   if(r==null)return false;
   try{
     foreach(var step in Routine.Parse(r.Steps)){
       if(step.Kind==StepKind.Emote&&(emotes.Find(step.Value) is not {} e||!PeerCommand(peer,e.Command,ready)))return false;
       if(step.Kind is StepKind.Body or StepKind.Design){
         bool body=step.Kind==StepKind.Body;
         var key=cfg.Access.Resolve(step.Kind,body?bodies:designs,step.Value);
         if(key==Guid.Empty||!PeerCategoryAllowed(peer,body?"c+":"gla"))return false;
       }
     }
     return true;
   }catch{return false;}
 }
}
