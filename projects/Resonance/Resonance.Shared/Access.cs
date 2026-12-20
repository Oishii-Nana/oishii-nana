using System;
using System.Collections.Generic;
using System.Linq;
namespace Resonance.Shared;

public sealed class Access {
 public HashSet<Guid> Designs=new(),Bodies=new();
 public bool Allows(StepKind kind,Guid id)=>kind switch {
   StepKind.Emote or StepKind.Wait=>true,
   StepKind.Design=>id!=Guid.Empty&&Designs.Contains(id),
   StepKind.Body=>id!=Guid.Empty&&Bodies.Contains(id),
   _=>false
 };
 public Guid Resolve(StepKind kind,Dictionary<Guid,string> list,string key){
   var id=DesignKeys.Resolve(list,key);
   return Allows(kind,id)?id:Guid.Empty;
 }
 public bool PublishRoutine(Routine r,Dictionary<Guid,string> designs,Dictionary<Guid,string> bodies,bool peer=false){
   if(r.Duo||!peer&&!r.Shared)return false;
   try{
     return Routine.Parse(r.Steps).All(s=>s.Kind switch {
       StepKind.Design=>Resolve(s.Kind,designs,s.Value)!=Guid.Empty,
       StepKind.Body=>Resolve(s.Kind,bodies,s.Value)!=Guid.Empty,
       _=>true
     });
   }catch(FormatException){return false;}
 }
 public IEnumerable<(string Id,string Label)> Catalog(Dictionary<Guid,string> designs,Dictionary<Guid,string> bodies,IEnumerable<Routine> routines)=>ListFor(designs,bodies,routines,false);
 public IEnumerable<(string Id,string Label)> PeerCatalog(Dictionary<Guid,string> designs,Dictionary<Guid,string> bodies,IEnumerable<Routine> routines)=>ListFor(designs,bodies,routines,true);
 IEnumerable<(string Id,string Label)> ListFor(Dictionary<Guid,string> designs,Dictionary<Guid,string> bodies,IEnumerable<Routine> routines,bool peer){
   foreach(var (id,name) in designs)
     if(Allows(StepKind.Design,id))yield return ("d"+id.ToString("N"),"预设 · "+name);
   foreach(var (id,name) in bodies)
     if(Allows(StepKind.Body,id))yield return ("b"+id.ToString("N"),"体型 · "+name);
   foreach(var r in routines)
     if(PublishRoutine(r,designs,bodies,peer))yield return ("c"+r.Id,r.Kind+" · "+r.Name);
 }
}
