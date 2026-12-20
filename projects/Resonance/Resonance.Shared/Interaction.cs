using System;
using System.Linq;
using System.Collections.Generic;
namespace Resonance.Shared;
public static class Interaction {
 public static bool Permit(int mask,int kind)=>kind>=0&&kind<6&&(mask&(1<<kind))!=0;
 public static bool Grant(string key)=>key=="catalog:allowed"||key.StartsWith("v:",StringComparison.Ordinal)||key.StartsWith("r:",StringComparison.Ordinal);
 public static void Replace(HashSet<string> dest,IEnumerable<string> source){
   var copy=source.Where(Grant).ToArray();
   dest.RemoveWhere(Grant);dest.UnionWith(copy);
 }
 public static string Move(string text,int from,int to){
   var items=text.Split(new[]{';','；'},StringSplitOptions.TrimEntries).ToList();
   if(from<0||from>=items.Count||to<0||to>=items.Count)return text;
   var item=items[from];items.RemoveAt(from);items.Insert(to,item);return string.Join("；",items);
 }
}
