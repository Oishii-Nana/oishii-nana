using System;
using System.Collections.Generic;

namespace Resonance.Shared;

public static class PeerCategoryPolicy {
 public static readonly string[] All={"动作","gla","c+","转义","组合"};
 public static string Category(string id){
   if(string.IsNullOrEmpty(id))return "";
   return id[0] switch {'d'=>"gla",'b'=>"c+",'s'=>"转义",'c'=>"组合",_=>"动作"};
 }
 public static bool Allows(HashSet<string> denied,string category)=>
   AllContains(category)&&!(denied?.Contains(category)??false);
 public static bool AllContains(string category)=>Array.IndexOf(All,category)>=0;
}
