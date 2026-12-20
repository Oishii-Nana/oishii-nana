using System;
using System.Collections.Generic;
using System.Linq;
namespace Resonance.Shared;
public static class Guard32 {
 public static bool Map(bool limited,uint local,uint remote)=>!limited||local!=0&&local==remote;
 public static bool Identity(string key,HashSet<string> denied)=>!string.IsNullOrWhiteSpace(key)&&!denied.Contains(key);
 public static bool Permit(bool enabled,bool paired,bool shared,HashSet<string> grants,string id)
   =>enabled&&paired&&Policy31.Allow(grants,id,shared);
 public static bool Started(bool offline,bool paused,bool? auto,bool hold)=>!offline&&!hold&&!paused&&auto!=false;
 public static bool Direct(HashSet<string> g,string id)=>g.Contains("v:"+id)&&g.Contains("r:"+id);
 static bool Preset(string x)=>x.Length==35&&x.StartsWith("r:")&&"db".Contains(x[2]);
 public static void Batch(HashSet<string> dest,IEnumerable<string> source,bool shared){
   if(!shared){Interaction.Replace(dest,source);return;}
   var keep=dest.Where(Preset).ToArray();
   Interaction.Replace(dest,source.Where(s=>!Preset(s)));
   dest.UnionWith(keep);
 }
 public static bool CanConnect(bool enabled,bool conflict,bool ready)=>enabled&&!conflict&&ready;
 public static double Backoff(int failures,double jitter)=>Math.Min(30,1<<Math.Clamp(failures,1,5))+Math.Clamp(jitter,0,1);
}
