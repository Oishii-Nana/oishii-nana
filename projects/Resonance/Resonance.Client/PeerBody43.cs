using System;
using System.Collections.Generic;
using System.Linq;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 bool SwitchPeerBody(Guid id){
   try{
     if(objects.LocalPlayer is not {} player||!player.HomeWorld.IsValid||Blocked||!bodies.TryGetValue(id,out var label)){
       bodyStatus="角色或 c+ 档案不可用";return false;
     }
     var index=player.ObjectIndex;
     var name=player.Name.TextValue;
     var home=player.HomeWorld.RowId;
     var enable=pi.GetIpcSubscriber<Guid,int>(BodyApi+"EnableByUniqueId");
     var disable=pi.GetIpcSubscriber<Guid,int>(BodyApi+"DisableByUniqueId");
     if(!enable.HasFunction||!disable.HasFunction){bodyStatus="当前 c+ 不支持普通档案切换";return false;}
     var list=pi.GetIpcSubscriber<IList<(Guid Id,string Name,string Path,List<(string,ushort,byte,ushort)> Characters,int Priority,bool Enabled)>>(BodyApi+"GetList").InvokeFunc();
     var profiles=list.Select(x=>new BodySwitch43.Profile(x.Id,x.Enabled,BodySwitch43.Matches(x.Characters,name,home))).ToArray();
     if(!profiles.Any(x=>x.Id==id&&x.Matches)){bodyStatus="c+ 未绑定当前角色，未切换";return false;}
     if(ownedBody.HasValue&&CurrentBody(index)==(0,ownedBody)&&!RestoreBody())return false;
     bool ok=BodySwitch43.Apply(id,profiles,()=>CurrentBody(index),(key,on)=>(on?enable:disable).InvokeFunc(key),out bodyStatus);
     bodyStatus+=" · "+label;Log(bodyStatus);return ok;
   }catch(Exception e){bodyStatus="c+ 档案切换不可用："+e.GetType().Name;return false;}
 }
}
