namespace Resonance.Shared;
public enum TellScope { Whitelist, Friends, Party, Everyone }
public static class TellPolicy {
 public static bool Allows(TellScope scope,bool identified,bool listed,bool friend,bool party) =>
   identified && (scope switch {
     TellScope.Whitelist=>listed,
     TellScope.Friends=>friend,
     TellScope.Party=>party,
     TellScope.Everyone=>true,
     _=>false
   });
 public static bool Match(string sender,uint world,string name,uint home)
   =>world>0&&world==home&&!string.IsNullOrWhiteSpace(name)&&sender==name;
}
