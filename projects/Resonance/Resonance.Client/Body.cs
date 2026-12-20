using System;
using System.Linq;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 const string BodyApi="CustomizePlus.Profile.";
 Dictionary<Guid,string> bodies=new(),bodyPaths=new();
 Guid? ownedBody;
 string bodyStatus="",bodySearch="";
 bool bodyLoaded;
 long nextBody;
 (int,Guid?) CurrentBody(ushort index)=>pi.GetIpcSubscriber<ushort,(int,Guid?)>(BodyApi+"GetActiveProfileIdOnCharacter").InvokeFunc(index);
 int RefreshBodies(){
   bodyLoaded=true;
   try{
     var list=pi.GetIpcSubscriber<IList<(Guid Id,string Name,string Path,List<(string,ushort,byte,ushort)>,int,bool)>>(BodyApi+"GetList").InvokeFunc();
     bodies=list.ToDictionary(x=>x.Id,x=>x.Name??"");
     bodyPaths=list.ToDictionary(x=>x.Id,x=>x.Path??"");
     
     bodyStatus="";
     return bodies.Count;
   }catch(Exception e){
     bodies=new();bodyPaths=new();
     bodyStatus="无法读取 Customize+，请确认已启用后稍候："+e.GetType().Name;return -1;
   }
 }
 static string BodyError(int ec)=>ec switch {
   1=>"角色不可用",2=>"体型数据无效",3=>"找不到体型",4=>"不支持此操作",_=>"接口返回 "+ec
 };
 bool RestoreBody(){
   if(ownedBody is not Guid id||id==Guid.Empty)return true;
   try{
     var code=pi.GetIpcSubscriber<Guid,int>(BodyApi+"DeleteTemporaryProfileByUniqueId").InvokeFunc(id);
     if(code!=0&&code!=3){bodyStatus=BodyError(code);return false;}
     ownedBody=null;RefreshBodies();
     bodyStatus=code==0?"已撤销本插件的临时体型":"临时体型已失效";
     return true;
   }catch{bodyStatus="撤销失败，请检查 Customize+ 后重试";return false;}
 }
 bool WearBody(Guid id){
   try{
     if(objects.LocalPlayer is not {} p){bodyStatus="请先登录角色";return false;}
     if(id==Guid.Empty||!bodies.TryGetValue(id,out var label)){bodyStatus="体型已变更，请刷新";return false;}
     var index=p.ObjectIndex;
     var (code,current)=CurrentBody(index);
     if(code!=0&&code!=3){bodyStatus=BodyError(code);return false;}
     if(code==0&&current!=ownedBody&&(!current.HasValue||!bodies.ContainsKey(current.Value))){
       bodyStatus="其他来源的临时体型正在生效，未覆盖";return false;
     }
     var (read,json)=pi.GetIpcSubscriber<Guid,(int,string)>(BodyApi+"GetByUniqueId").InvokeFunc(id);
     if(read!=0||string.IsNullOrWhiteSpace(json)){bodyStatus="无法读取体型："+BodyError(read);return false;}
     if(ownedBody!=null&&!RestoreBody())return false;
     var (result,temp)=pi.GetIpcSubscriber<ushort,string,(int,Guid?)>(BodyApi+"SetTemporaryProfileOnCharacter").InvokeFunc(index,json);
     if(result!=0||temp==null||temp==Guid.Empty){bodyStatus="切换失败："+BodyError(result);return false;}
     Log("体型 · "+label);ownedBody=temp;
     bodyStatus="已临时应用："+label;return true;
   }catch(Exception e){bodyStatus="体型切换失败："+e.GetType().Name;return false;}
 }
 void SpeechBody(string key){
   var now=Environment.TickCount64;
   if(now<nextBody){tellStatus="体型切换间隔为 2 秒";return;}
   nextBody=now+2000;
   if(RefreshBodies()<0){tellStatus=bodyStatus;return;}
   var id=DesignKeys.Resolve(bodies,key);
   if(id==Guid.Empty){tellStatus="项目不存在或重名";return;}
   WearBody(id);tellStatus=bodyStatus;
 }
 void BodyTab(){
   if(page!="体型")return;
   {
     if(!bodyLoaded)RefreshBodies();
     if(bodyStatus!="")Wrap(bodyStatus);
     ImGui.Checkbox("只看收藏##body",ref favoriteBodies);
     ImGui.SameLine();ImGui.Checkbox("仅已共享",ref shapes.Shared);
     SearchLine("搜索体型名称或目录",ref bodySearch);
     Browse("body",shapes,PresetRows(shapes,bodies,bodyPaths,bodySearch,favoriteBodies,"b",cfg.Access.Bodies),
       x=>x.Key.ToString("N"),x=>LocalGroups.Folder(bodyPaths.GetValueOrDefault(x.Key,"")),pair=>{
       var (id,name)=pair;
       Wrap(name);
       Favorite("b"+id);ImGui.SameLine();AccessBox(StepKind.Body,id);
       if(ImGui.Button("应用"))WearBody(id);
       ImGui.SameLine();
       if(ImGui.Button("复制口令")){
         if(!EmoteLookup.ValidPrefix(cfg.TellPrefix))bodyStatus="请先在「发言控制」页设置关键词";
         else{ImGui.SetClipboardText(cfg.TellPrefix+" 体型 "+DesignKeys.Key(bodies,id));bodyStatus="已复制频道口令";}
       }

     });
   }
 }
}