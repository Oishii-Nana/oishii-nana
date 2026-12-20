using System;
using System.Collections.Generic;
using System.Linq;
namespace Resonance.Shared;

// Execute synchronously once. No timer, lease, logout restore or profile-content writes.
public static class BodySwitch43 {
 public record Profile(Guid Id,bool Enabled,bool Matches);
 public static bool Matches(List<(string Name,ushort World,byte Type,ushort Sub)> actors,string name,uint home)
   =>home>0&&home<ushort.MaxValue&&!string.IsNullOrWhiteSpace(name)&&actors!=null&&actors.Any(a=>a.Type==1&&(a.World==home||a.World==ushort.MaxValue)&&string.Equals(a.Name,name,StringComparison.OrdinalIgnoreCase));
 public static bool Apply(Guid target,Profile[] profiles,Func<(int,Guid?)> read,Func<Guid,bool,int> change,out string note){
   note="c+ 档案不可用";
   var to=profiles.SingleOrDefault(x=>x.Id==target);
   if(target==Guid.Empty||to?.Matches!=true){note="c+ 未绑定当前角色，未切换";return false;}
   var (code,id)=read();
   if(!(code==3&&id==null)&&!(code==0&&id.HasValue&&id!=Guid.Empty)){note="无法读取当前 c+";return false;}
   var from=profiles.SingleOrDefault(x=>x.Id==id);
   if(id!=null&&(from?.Matches!=true||!from.Enabled)){note="当前 c+ 受临时档案或其他来源控制，未覆盖";return false;}
   if(id==target){note="当前已是该 c+";return true;}
   bool disabled=false,enabled=false;
   try{
     if(from!=null){
       if(change(from.Id,false)!=0){note="原 c+ 无法停用";return false;}
       disabled=true;
     }
     if(!to.Enabled){
       if(change(to.Id,true)!=0)throw new InvalidOperationException();
       enabled=true;
     }
     if(read()!=(0,(Guid?)target))throw new InvalidOperationException();
     note="已切换 c+";return true;
   }catch{
     bool ok=true;
     try{if(enabled)ok=change(target,false)==0;}catch{ok=false;}
     try{if(disabled)ok&=change(from.Id,true)==0;}catch{ok=false;}
     try{ok&=read()==(code,id);}catch{ok=false;}
     note=ok?"c+ 切换未生效，已恢复原状态":"c+ 切换失败，请检查档案启用状态";
     return false;
   }
 }
}
