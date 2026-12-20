using System;
using System.Collections.Generic;
using System.Linq;
namespace Resonance.Shared;
public static class DesignKeys {
 static bool ReadKey(string arg,string tag,string legacy,out string key){
   key="";
   if(arg==null)return false;
   int split=arg.AsSpan().IndexOfAny(' ', '　');
   if(split<=0)return false;
   var prefix=arg.AsSpan(0,split);
   if(!prefix.Equals(tag,StringComparison.OrdinalIgnoreCase)&&!prefix.SequenceEqual(legacy))return false;
   key=arg[(split+1)..].Trim();
   return true;
 }
 public static bool ParseBody(string arg,out string key)=>ReadKey(arg,"c+","体型",out key);
 public static bool Parse(string arg,out string key)=>ReadKey(arg,"gla","预设",out key);
 public static Guid Resolve(Dictionary<Guid,string> list,string key){
   if(string.IsNullOrWhiteSpace(key))return Guid.Empty;
   if(key.StartsWith("#")&&Guid.TryParseExact(key.Substring(1),"N",out var id))
     return list.ContainsKey(id)?id:Guid.Empty;
   var matches=list.Where(x=>string.Equals(EmoteLookup.Clean(x.Value),EmoteLookup.Clean(key),StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
   return matches.Length==1?matches[0].Key:Guid.Empty;
 }
 public static string Key(Dictionary<Guid,string> list,Guid id){
   var name=list[id]?.Trim()??"";
   return Resolve(list,name)==id&&name.Length<=220&&!name.Any(char.IsControl)?name:"#"+id.ToString("N");
 }
}