using System;
using System.Collections.Generic;
namespace Resonance.Shared;
public static class LocalGroups {
 public static string Folder(string full){
   var parts=(full??"").Replace('\\','/').Split('/',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
   return parts.Length<2?"":string.Join("/",parts,0,parts.Length-1);
 }
 public static IEnumerable<string> Parents(string path){
   if(path==""){yield return "";yield break;}
   for(int i=0;i<path.Length;i++)if(path[i]=='/')yield return path.Substring(0,i);
   yield return path;
 }
 public static bool Matches(string path,string selected,bool custom)
   =>selected==null||path==selected||!custom&&selected!=""&&path.StartsWith(selected+"/",StringComparison.Ordinal);
}
