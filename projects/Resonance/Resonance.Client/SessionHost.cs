using System;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;

// One completely new session per character. No references to settings survive a switch.
public sealed class SessionHost:IDalamudPlugin {
 readonly IFramework fw;
 readonly IDalamudPluginInterface pi;
 readonly IClientState client;
 readonly IObjectTable objects;
 readonly IPluginLog log;
 readonly Func<string,Plugin> create;
 Plugin session;
 string owner="",problem="";
 ulong objectId;
 long retry;
 bool disposed;
 string previousOwner="";
 public SessionHost(IDalamudPluginInterface pi,ICommandManager commands,IObjectTable objects,IDataManager data,IChatGui chat,ITargetManager target,IFramework framework,IPartyList party,ICondition condition,IClientState client,IPluginLog log){
   this.pi=pi;fw=framework;this.objects=objects;this.client=client;this.log=log;
   create=key=>new Plugin(pi,commands,objects,data,chat,target,framework,party,condition,client,log,key);
   fw.Update+=Tick;pi.UiBuilder.Draw+=Warning;
 }
 void Close(){
   var old=session;if(old!=null)previousOwner=owner;session=null;owner="";objectId=0;problem="";
   old?.Dispose();
 }
 void Tick(IFramework _){
   if(disposed)return;
   if(!client.IsLoggedIn){if(session!=null||problem!="")Close();return;}
   if(objects.LocalPlayer is not {} p||!p.HomeWorld.IsValid)return;
   if(session!=null&&p.GameObjectId==objectId)return;
   if(Environment.TickCount64<retry)return;
   try{
     var who=Shortcut.Character(p.Name.TextValue,p.HomeWorld.Value.Name.ExtractText());
     if(string.IsNullOrEmpty(who))return;
     if(who!=owner){
       Close();
       session=create(who);if(previousOwner!=""&&previousOwner!=who)session.AfterSwitch();owner=who;
     }
     objectId=p.GameObjectId;
   }catch(Exception ex){
     retry=Environment.TickCount64+5000;
     if(problem=="")log.Warning("Resonance profile unavailable: {Reason}",ex.GetType().Name);
     problem="档案被另一窗口占用、绑定冲突或无法读取。已暂停，5 秒后重试。";
   }
 }
 void Warning(){
   if(problem=="")return;
   try{if(ImGui.Begin("共鸣 · 档案暂停###ResonanceGuard",ImGuiWindowFlags.AlwaysAutoResize))ImGui.TextUnformatted(problem);}
   finally{ImGui.End();}
 }
 public void Dispose(){disposed=true;fw.Update-=Tick;pi.UiBuilder.Draw-=Warning;Close();}
}
