using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 Dictionary<Guid,string> designs=new();
 string lookStatus="",designQuery="";
 bool designsLoaded;
 long nextLook;
 int RefreshDesigns(){
   designsLoaded=true;
   try{
     designs=pi.GetIpcSubscriber<Dictionary<Guid,string>>("Glamourer.GetDesignList.V2").InvokeFunc()
       .ToDictionary(x=>x.Key,x=>x.Value??"");
     ReadDesignFolders();
     lookStatus="";
     return designs.Count;
   }catch{designs=new();lookStatus="无法连接 Glamourer，请启用后稍候";return -1;}
 }
 static string LookError(int code)=>code switch {
   1=>"没有发生变化",2=>"未找到当前角色",3=>"角色形态不支持",4=>"预设已不存在",
   5=>"装备不适用于此部位",6=>"外观被锁定",7=>"外观状态不可用",8=>"外观解析失败",
   _=>"Glamourer 返回 "+code
 };
 bool ChangeLook(string label,Func<int,int> apply){
   var player=objects.LocalPlayer;
   if(player==null){lookStatus="请先登录";return false;}
   try{
     int i=player.ObjectIndex;
     var result=apply(i);
     if(result!=0){lookStatus=LookError(result);return false;}
     Log("外观 · "+label);lookStatus="已应用："+label;return true;
   }catch(Exception ex){lookStatus="外观接口不可用："+ex.GetType().Name;return false;}
 }
 // Glamourer ApplyFlag: Once=1, Equipment=2, Customization=4. Never set Lock.
 static ulong DesignFlags(bool gearOnly)=>gearOnly?3UL:7UL;
 bool WearDesign(Guid id,bool gearOnly=false){
   if(!designs.TryGetValue(id,out var name)){lookStatus="请刷新预设";return false;}
   return ChangeLook(gearOnly?"仅装备 · "+name:name,i=>pi.GetIpcSubscriber<Guid,int,uint,ulong,int>("Glamourer.ApplyDesign").InvokeFunc(id,i,0,DesignFlags(gearOnly)));
 }
 void SpeechDesign(string key){
   var now=Environment.TickCount64;
   if(now<nextLook){tellStatus="预设切换间隔为 2 秒";return;}
   nextLook=now+2000;
   if(RefreshDesigns()<0){tellStatus=lookStatus;return;}
   var id=DesignKeys.Resolve(designs,key);
   if(id==Guid.Empty){tellStatus="项目不存在或重名";return;}
   WearDesign(id);tellStatus=lookStatus;
 }
 void AppearanceTab(){
   if(page!="外观")return;
   {
     if(!designsLoaded)RefreshDesigns();
     if(lookStatus!="")Wrap(lookStatus);
     ImGui.Checkbox("只看收藏##look",ref favoriteDesigns);
     ImGui.SameLine();ImGui.Checkbox("仅已共享",ref looks.Shared);
     SearchLine("搜索预设名称或目录",ref designQuery);
     Browse("design",looks,PresetRows(looks,designs,designFolders,designQuery,favoriteDesigns,"d",cfg.Access.Designs),
       x=>x.Key.ToString("N"),x=>designFolders.GetValueOrDefault(x.Key,""),pair=>{
       var (id,name)=pair;
       Wrap(name);
       Favorite("d"+id);ImGui.SameLine();AccessBox(StepKind.Design,id);
       if(ImGui.Button("应用"))WearDesign(id);
       ImGui.SameLine();
       if(ImGui.Button("复制口令")){
         if(!EmoteLookup.ValidPrefix(cfg.TellPrefix))lookStatus="请先在「发言控制」页保存关键词";
         else{ImGui.SetClipboardText(cfg.TellPrefix+" 预设 "+DesignKeys.Key(designs,id));lookStatus="已复制频道口令";}
       }

     });
   }
 }
}