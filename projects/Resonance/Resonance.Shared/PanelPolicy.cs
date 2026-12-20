using System;
using System.Collections.Generic;
namespace Resonance.Shared;
public static class PanelPolicy {
 public static bool CanRun(HashSet<string> grants,string key,bool catalog,string issued,string received)
   => !string.IsNullOrEmpty(received)&&issued==received&&grants.Contains("r:"+key)&&
      grants.Contains(catalog?"catalog:allowed":"v:"+key);
 public static string Category(string id,string name)=>PeerCategoryPolicy.Category(id);
}
