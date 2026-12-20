using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Concurrent;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 FileSystemWatcher watcher;
 readonly ConcurrentQueue<string> invalidatedFiles=new();
 int invalidateAll;
 long changeAt;
 int filesChanged;
 bool IndexChanged=>Volatile.Read(ref filesChanged)!=0;
 bool StableIndex=>!IndexChanged&&scan==null&&pending.Count==0&&cache!=null&&errors==0&&issue==""&&!items.ContainsValue(0);
 void WatchMods(){
   if(watcher!=null&&watcher.Path==root&&watcher.EnableRaisingEvents)return;
   watcher?.Dispose();watcher=null;
   try{
     var w=new FileSystemWatcher(root,"*.json"){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.LastWrite|NotifyFilters.FileName|NotifyFilters.Size};
     void Signal(string path=null){
       if(path==null)Interlocked.Exchange(ref invalidateAll,1);else invalidatedFiles.Enqueue(path);
       Interlocked.Exchange(ref changeAt,Environment.TickCount64);Volatile.Write(ref filesChanged,1);
     }
     void Changed(object _,FileSystemEventArgs e){
       var name=Path.GetFileName(e.Name??"").ToLowerInvariant();
       if(name=="meta.json"||name=="default_mod.json"||name.StartsWith("group_")||e.ChangeType==WatcherChangeTypes.Renamed)Signal(e.FullPath);
     }
     w.Changed+=Changed;w.Created+=Changed;w.Deleted+=Changed;
     w.Renamed+=(sender,e)=>{Changed(sender,e);Signal(e.OldFullPath);};
     w.Error+=(_,_)=>Signal();
     watcher=w;w.EnableRaisingEvents=true;
   }catch{watcher?.Dispose();watcher=null;}
 }
 readonly Dictionary<string,string> signatures=new();
 string Effect(string cmd){
   var ids=PlayIds(cmd);
   if(ids.Length==0||!StableIndex)return null;
   var parts=new List<string>();
   foreach(var id in ids){
     if(active.TryGetValue(id,out var m))parts.Add(m.Key());
     else if(items.ContainsValue(id))return null;
     else parts.Add("base:"+id);
   }
   return string.Join(",",parts);
 }
 string Signature(Routine r){
   var parts=new List<string>();
   try{
     foreach(var step in Routine.Parse(r.Steps)){
       if(step.Kind!=StepKind.Emote)continue;
       var effect=Effect(emotes.Find(step.Value)?.Command??"");
       if(effect==null)return null;
       parts.Add(effect);
     }
     return parts.Count==0?"":Archive.Digest(string.Join(";",parts));
   }catch{return null;}
 }
 void SnapshotEffects(){
   signatures.Clear();
   foreach(var r in cfg.Routines.Where(x=>!x.Duo))signatures["c"+r.Id]=Signature(r);
   foreach(var s in cfg.Shortcuts){
     if(emotes.ForPlayback(s.Command)==null){signatures[s.Id]="";continue;}
     signatures[s.Id]=Effect(s.Command) is {} effect?Archive.Digest(effect):null;
   }
   if(!StableIndex)return;
   bool changed=false;
   foreach(var (id,value) in signatures)
     if(!string.IsNullOrEmpty(value))changed|=cfg.Effects.TryAdd(id,value);
   if(changed)Save();
 }
 bool CurrentEffect(string id){
   if(!signatures.TryGetValue(id,out var sig))return false;
   return sig==""||sig!=null&&StableIndex&&cfg.Effects.TryGetValue(id,out var baseline)&&baseline==sig;
 }
 void InvalidateEffects(){
   lastResults=null;dirty=true;refs.Clear();CancelPeer();
   if(queued?.Request.Design==null)queued=null;
   if(running?.Sender!=null&&running.Plan.Any(x=>x.Step.Kind==StepKind.Emote))EndRoutine("动作来源已变化");
 }
}
