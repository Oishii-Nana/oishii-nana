using System.Collections.Generic;
namespace Resonance.Shared;
public static class Policy31 {
 public static bool Allow(HashSet<string> grants,string key,bool shared)=>
   key?.Length==33&&"dbc".Contains(key[0])&&(shared&&key[0]!='c'||grants.Contains("catalog:allowed")&&grants.Contains("r:"+key));
}
