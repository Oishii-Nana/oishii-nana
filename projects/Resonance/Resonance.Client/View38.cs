using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
namespace Resonance.Client;
public sealed partial class Plugin {
 sealed class View38 {
   public string Page {get;set;}
   public string Link {get;set;}
   public bool Small {get;set;}
   public bool Online {get;set;}
   public string[] Choices {get;set;}
   public float[] Scroll {get;set;}
   public Dictionary<string,bool> Trees {get;set;}=new();
 }
 View38 view=new();
 string viewFile,viewSaved;
 long viewDue;
 bool RememberTree(string label,string key){
   if(view.Trees.TryGetValue(key,out var on))ImGui.SetNextItemOpen(on,ImGuiCond.Always);
   var openNow=ImGui.TreeNode(label);
   view.Trees[key]=openNow;
   return openNow;
 }
 void RestoreView(){
   viewFile=Path.Combine(profile.Folder,"view38.json");
   try{
     if(!File.Exists(viewFile))return;
     var v=JsonSerializer.Deserialize<View38>(File.ReadAllText(viewFile));
     if(v==null)return;
     if(v.Page=="频道控制")v.Page="发言控制";
     v.Trees??=new();view=v;
     chosenLink=v.Link??"";compact=v.Small;onlineOnly=v.Online;
     for(int i=0;i<sub.Length;i++)if(Array.IndexOf(sub[i],v.Page)>=0){page=last[i]=v.Page;section=i;}
     var all=new[]{gestures,looks,shapes};
     if(v.Choices?.Length==3&&v.Scroll?.Length==3)for(int j=0;j<3;j++){
       all[j].Choice=v.Choices[j];all[j].Scroll=Math.Max(0,v.Scroll[j]);all[j].Restore=2;
     }
   }catch{viewFile=null;}
 }
 void SaveView(bool force){
   if(viewFile==null||!force&&(!open||Environment.TickCount64<viewDue))return;
   viewDue=Environment.TickCount64+2000;
   try{
     view.Page=page;view.Link=chosenLink;view.Small=compact;view.Online=onlineOnly;
     view.Choices=new[]{gestures.Choice,looks.Choice,shapes.Choice};
     view.Scroll=new[]{gestures.Scroll,looks.Scroll,shapes.Scroll};
     var data=JsonSerializer.Serialize(view);
     if(data==viewSaved)return;
     var temp=viewFile+".tmp";
     File.WriteAllText(temp,data);
     if(File.Exists(viewFile))File.Replace(temp,viewFile,viewFile+".bak");else File.Move(temp,viewFile);
     viewSaved=data;
   }catch{viewDue=Environment.TickCount64+60000;}
 }
}
