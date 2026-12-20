using System;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 sealed class Browser {
   public string Choice;
   public bool Shared;
   public object Source,Rows,Shown;
   public SortedDictionary<string,int> Counts;
   public string Selected;
   public (object,string,bool,bool,int) Key;
   public KeyValuePair<Guid,string>[] Results;
   public float[] Heights;
   public float Width,Font;
   public float Scroll;
   public int Restore;

 }
 readonly Browser gestures=new(),looks=new(),shapes=new();
 readonly Dictionary<Guid,string> designFolders=new();
 readonly Dictionary<string,string> modFolders=new(StringComparer.OrdinalIgnoreCase);
 readonly Queue<string> folderJobs=new();
 void ReadModFolders(){
   folderJobs.Clear();
   var dirs=hits.Values.Select(x=>x.Dir).ToHashSet(StringComparer.OrdinalIgnoreCase);
   foreach(var k in modFolders.Keys.Where(k=>!dirs.Contains(k)).ToArray())modFolders.Remove(k);
   foreach(var dir in dirs)folderJobs.Enqueue(dir);
 }
 void FolderTick(){
   if(folderJobs.Count==0)return;
   lastResults=null;
   var start=System.Diagnostics.Stopwatch.GetTimestamp();
   for(int j=0;j<8&&folderJobs.TryDequeue(out var dir);j++){
     try{
       var (ec,path,_,_)=pi.GetIpcSubscriber<string,string,(int,string,bool,bool)>("Penumbra.GetModPath.V5").InvokeFunc(dir,"");
       if(ec==0)modFolders[dir]=LocalGroups.Folder(path);else modFolders.Remove(dir);
       if(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds>=1)break;
     }catch{folderJobs.Clear();break;}
   }
 }
 void ReadDesignFolders(){
   designFolders.Clear();
   try{
     var all=pi.GetIpcSubscriber<Dictionary<Guid,(string,string,uint,bool)>>("Glamourer.GetDesignListExtended").InvokeFunc();
     foreach(var (id,info) in all)designFolders[id]=LocalGroups.Folder(info.Item2);
   }catch{ /* list remains usable without the optional folder API */ }
 }
 static void SearchLine(string hint,ref string query){
   ImGui.SetNextItemWidth(Math.Max(100,ImGui.GetContentRegionAvail().X-74));
   ImGui.InputTextWithHint("##find"+hint,hint,ref query,128);
   ImGui.SameLine();if(ImGui.Button("清空##"+hint))query="";
 }
 bool sharedActions;
 (bool,bool) lastShared;
 bool ActionShared()=>localServer&&state!=null&&ActionReady()&&state.friends.Any(f=>!Account.Muted.Contains(f.link)&&PeerCategoryAllowed(f,"动作")&&PeerOK(f));
 KeyValuePair<Guid,string>[] PresetRows(Browser b,Dictionary<Guid,string> data,Dictionary<Guid,string> folders,string q,bool star,string prefix,HashSet<Guid> allowed){
   var key=((object)data,q,star,b.Shared,viewRevision);
   if(b.Results==null||b.Key!=key){
     b.Results=data.Where(x=>(!b.Shared||allowed.Contains(x.Key))&&(!star||cfg.Favorites.Contains(prefix+x.Key))&&
       (q.Length==0||(x.Value+" "+folders.GetValueOrDefault(x.Key,"")).Contains(q,StringComparison.OrdinalIgnoreCase))).OrderBy(x=>x.Value).ToArray();
     b.Key=key;
   }
   return b.Results;
 }
 void Browse<T>(string scope,Browser b,IEnumerable<T> source,Func<T,string> id,Func<T,string> folder,Action<T> draw){
   ImGui.PushID(scope);
   var wide=ImGui.GetContentRegionAvail().X>575;
   ImGui.BeginChild("folders",new Vector2(wide?Math.Clamp(ImGui.GetContentRegionAvail().X*.27f,165,260):0,wide?0:150),true);
   Accent("原目录");
   ImGui.Separator();
   if(!ReferenceEquals(source,b.Source)){
     var rows=source.Select(x=>(item:x,path:folder(x)??"")).ToArray();
     var countMap=new SortedDictionary<string,int>(StringComparer.Ordinal);
     foreach(var row in rows)foreach(var p in LocalGroups.Parents(row.path))countMap[p]=countMap.GetValueOrDefault(p)+1;
     b.Source=source;b.Rows=rows;b.Counts=countMap;b.Shown=null;
   }
   var all=((T item,string path)[])b.Rows;
   var counts=b.Counts;
   void Pick(string key,string title,int n){
     if(ImGui.Selectable(title.Replace("#","＃")+"  ("+n+")###"+(key==null?"all":"f:"+key),key==b.Choice))b.Choice=key;
     if(key!=null&&key!=""&&ImGui.IsItemHovered())ImGui.SetTooltip(key.Replace("%","%%"));
   }
   Pick(null,"全部",all.Length);
   foreach(var (key,count) in counts){
     var title=key==""?"根目录":new string(' ',key.Count(c=>c=='/')*3)+key.Substring(key.LastIndexOf('/')+1);
     Pick(key,title,count);
   }
   ImGui.EndChild();
   if(wide)ImGui.SameLine();
   ImGui.BeginChild("items",Vector2.Zero,true);
   try{
     if(b.Shown==null||b.Selected!=b.Choice){
       b.Shown=all.Where(x=>LocalGroups.Matches(x.path,b.Choice,false)).ToArray();
       if(b.Selected!=b.Choice&&b.Restore==0)ImGui.SetScrollY(0);
       b.Selected=b.Choice;b.Heights=null;
     }
     var shown=((T item,string path)[])b.Shown;
     if(b.Restore>0&&shown.Length>0){ImGui.SetScrollY(b.Scroll);b.Restore--;}
     else if(b.Restore==0)b.Scroll=ImGui.GetScrollY();
     if(ImGui.SmallButton("刷新目录")){
       if(scope=="action")ReadModFolders();else if(scope=="body")RefreshBodies();else RefreshDesigns();
     }
     ImGui.SameLine();
     Accent((b.Choice==null?"全部":b.Choice==""?"根目录":b.Choice)+"   ·   "+shown.Length+" 项");
     if(shown.Length==0)Wrap("没有匹配项，请清空搜索或切换到全部。");
     float width=ImGui.GetContentRegionAvail().X,font=ImGui.GetFontSize();
     if(b.Heights==null||width!=b.Width||font!=b.Font){
       b.Heights=new float[shown.Length];b.Width=width;b.Font=font;
     }
     float top=ImGui.GetScrollY(), bottom=top+ImGui.GetWindowHeight(),skip=0;
     void Pad(){if(skip>0){ImGui.Dummy(new Vector2(0,Math.Max(0,skip-ImGui.GetStyle().ItemSpacing.Y)));skip=0;}}
     for(int i=0;i<shown.Length;i++){
       float y=ImGui.GetCursorPosY()+skip;
       float height=b.Heights[i]>0?b.Heights[i]:ImGui.GetFrameHeightWithSpacing()*(scope=="action"?1.3f:2.3f);
       if(shown.Length>60&&(y+height<top-150||y>bottom+150)){skip+=height;continue;}
       Pad();float start=ImGui.GetCursorPosY();
       var row=shown[i];
       ImGui.Separator();
       ImGui.PushID(id(row.item));
       try{
         draw(row.item);
       }finally{ImGui.PopID();}
       b.Heights[i]=ImGui.GetCursorPosY()-start;
     }
     Pad();
   }finally{ImGui.EndChild();ImGui.PopID();}
 }
}