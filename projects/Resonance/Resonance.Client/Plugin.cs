using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Game.Command;
using Dalamud.Bindings.ImGui;
using Dalamud.Configuration;
using Lumina.Excel.Sheets;
using Resonance.Shared;
[assembly:System.Reflection.AssemblyVersion("0.1.46.0")]
namespace Resonance.Client;
public class PairAccount {
 public Dictionary<string,HashSet<string>> Shares=new();
 public Dictionary<string,HashSet<string>> DeniedCategories=new();
 public HashSet<string> Muted=new();
 public Dictionary<string,string> FriendNotes=new();
 public string Token="";
 public Dictionary<string,HashSet<string>> Archived=new();
}
public class Settings:IPluginConfiguration {
 public Dictionary<string,PairAccount> Services=new();
 public string Endpoint="";
 public int Version{get;set;}=1;
 public Dictionary<string,string> Notes=new();
 public HashSet<string> Stars=new();
 public bool Paused,Background,NotifyFriends;
 public bool? LocalListen41;
 public bool ListenByDefault=true,ListenOffline41;
 public HashSet<string> DirectLinks46=new();
 public HashSet<string> ModNameLinks=new(),HiddenGameId44=new();
 public Dictionary<string,string> AutoIds44=new();
 public HashSet<string> Channels,Denied=new(),ConfirmedChannels=new();
 public bool SplitDone,SendIdentity;

 public bool SharedPresets,Offline,SameMap;
 public bool? AutoSync;
 public int ConfirmMask;
 public HashSet<string> Manual=new();
 public string BoundCharacter="";
 public Dictionary<int,int> Masks=new();
 public HashSet<string> Favorites=new();
 public Dictionary<string,string> FriendGroups=new();
 public Dictionary<string,HashSet<string>> Shares=new();
 public Dictionary<string,string> Excluded {get;set;}
 public Dictionary<string,Memo> Library {get;set;}=new();
 public HashSet<string> Muted=new();
 public Dictionary<string,string> FriendNotes=new();
 public List<Shortcut> Shortcuts=new();
 public TellScope Scope=TellScope.Whitelist;
 public HashSet<string> TellList=new();
 public List<Routine> Routines=new();
 public Access Access=new();
 public Dictionary<string,string> Effects=new();
 public Dictionary<string,string> LocalGroups=new();
 public string TellPrefix="";
 public string[] ExtraWords=Array.Empty<string>();
 public HashSet<uint> DisabledActions=new();
 public string Token="";
}
public sealed partial class Plugin:IDisposable {
 readonly IDalamudPluginInterface pi;
 readonly ICommandManager commands;
 readonly IObjectTable objects;
 readonly IPluginLog logger;
 bool syncSeen;
 readonly IDataManager data;
 readonly PairProfile profile;
 readonly Settings cfg;
 readonly CancellationTokenSource stop=new();
 bool open=true,onlyStars,auto=true;
 string search="",status="进入游戏后点击识别",collection="";
 record ActionRow(uint Id,string Name,string Cmd,List<string> Keys);
 readonly List<ActionRow> rows=new();
 Dictionary<string,string> mods=new();
 readonly Dictionary<string,List<ActionRow>> index=new();
 Dictionary<uint,Scan.Winner> hits=new(),building=new();
 readonly Queue<string> pending=new();
 Task<(HashSet<string> Paths,int Errors)> scan;
 string root="";
 int errors,unknown;
 Guid current;
 DateTime next=DateTime.MaxValue;
 public Plugin(IDalamudPluginInterface pluginInterface,ICommandManager commandManager,IObjectTable objectTable,IDataManager dataManager,IChatGui chatGui,ITargetManager targetManager,IFramework gameFramework,IPartyList partyList,ICondition condition,IClientState clientState,IPluginLog logger,string character){
   this.logger=logger;client=clientState;
   cond=condition;
   party=partyList;
   framework=gameFramework;
   targets=targetManager;
   chat=chatGui;
   pi=pluginInterface;commands=commandManager;objects=objectTable;data=dataManager;

   profile=PairProfile.OpenGame(pi.GetPluginConfigDirectory(),character,pi.ConfigFile.FullName);
   try{
   cfg=profile.Test?profile.Read<Settings>():pi.GetPluginConfig() as Settings??new Settings();
   if(!string.IsNullOrEmpty(cfg.BoundCharacter)&&cfg.BoundCharacter!=character)throw new IOException("绑定变化");
   lastCharacter=character;cfg.Library??=new();cfg.Masks??=new();cfg.Favorites??=new();cfg.FriendGroups??=new();
   cfg.Services??=new();cfg.Denied=new(cfg.Denied??new(),StringComparer.OrdinalIgnoreCase);cfg.Manual??=new();cfg.ConfirmedChannels??=new();cfg.Channels??=new HashSet<string>{Dalamud.Game.Text.XivChatType.TellIncoming.ToString()};
   cfg.Endpoint=ServiceAddress.Family;
   cfg.Access??=new();cfg.Access.Designs??=new();cfg.Access.Bodies??=new();
   cfg.Effects??=new();cfg.LocalGroups??=new();
   cfg.Routines??=new();
   cfg.Shortcuts??=new();cfg.TellList??=new();
   if(!Enum.IsDefined(cfg.Scope))cfg.Scope=TellScope.Whitelist;
   cfg.DisabledActions??=new();cfg.AutoIds44??=new();cfg.HiddenGameId44??=new();cfg.DirectLinks46??=new();
   cfg.ExtraWords??=Array.Empty<string>();
   prefix=string.Join(" ",new[]{cfg.TellPrefix}.Concat(cfg.ExtraWords));
   RestoreView();InitSharing();listen=(!cfg.Paused||cfg.ListenOffline41)&&(cfg.LocalListen41??cfg.ListenByDefault);
   cfg.Excluded??=new(){{"088d8e1d-6983-45b4-ac9d-8a40d9572133","【VRC】Kipfel 猫猫"}};
   foreach(var cmd in new[]{"/resonance","/reson"})commands.AddHandler(cmd,new CommandInfo((_,_)=>Toggle()){HelpMessage="打开共鸣"});
   framework.Update+=PlayPending;
   chat.ChatMessageHandled+=HandledTell;
   chat.ChatMessageUnhandled+=OnTell;
   pi.UiBuilder.Draw+=Draw;pi.UiBuilder.OpenMainUi+=Show;pi.UiBuilder.OpenConfigUi+=Show;logger.Information("Resonance 0.1.46.0 ready; shared={Shared}; second={Second}",cfg.SharedPresets,profile.Test);}catch{profile.Dispose();throw;}
 }
 void Toggle()=>open=!open;
 void Show()=>open=true;
 int viewRevision;
 void Save(){viewRevision++;lastResults=null;filtered=null;if(profile.Test)profile.Write(cfg);else pi.SavePluginConfig(cfg);}
 bool disposed;
 public void Dispose(){if(disposed)return;disposed=true;try{
   SaveView(true);framework.Update-=PlayPending;loader?.Dispose();watcher?.Dispose();
   RestoreBody();
   chat.ChatMessageHandled-=HandledTell;
   chat.ChatMessageUnhandled-=OnTell;
   stop.Cancel();http.Dispose();
   pi.UiBuilder.Draw-=Draw;pi.UiBuilder.OpenMainUi-=Show;pi.UiBuilder.OpenConfigUi-=Show;
   foreach(var cmd in new[]{"/resonance","/reson"})commands.RemoveHandler(cmd);}finally{profile.Dispose();}
 }
 IEnumerator<int> loader;
 bool loaded,loadError;
 bool Load(){
   if(loaded)return true;
   if(loadError)return false;
   var start=System.Diagnostics.Stopwatch.GetTimestamp();
   loader??=IndexEmotes().GetEnumerator();
   try{
     while(loader.MoveNext()){
       if(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds>=1.5){
         status="正在载入动作 · "+rows.Count;return false;
       }
     }
     loader.Dispose();loader=null;loaded=true;dirty=true;
     return true;
   }catch{loadError=true;throw;}
 }
 IEnumerable<int> IndexEmotes(){
   foreach(var e in data.GetExcelSheet<Emote>()){
     var cmd=e.TextCommand.IsValid&&e.TextCommand.RowId!=0?e.TextCommand.Value.Command.ExtractText():"";
     var name=e.Name.ExtractText();
     if(Scan.Facial(name)||name.Length==0||name=="改变姿势"&&cmd!="/changepose")continue; if(!cmd.StartsWith("/"))cmd="";
     if(cmd!=""){
       var t=e.TextCommand.Value;
       emotes.Add(name,cmd,t.ShortCommand.ExtractText(),t.Alias.ExtractText(),t.ShortAlias.ExtractText());
     }
     var row=new ActionRow(e.RowId,name,cmd,new());
     rows.Add(row);
     if(cmd=="/changepose")index["@changepose"]=new(){row};
     foreach(var a in e.ActionTimeline){
       if(!a.IsValid||a.RowId==0)continue;
       var key=a.Value.Key.ExtractText().ToLowerInvariant();
       if(key.Length==0)continue;
       row.Keys.Add(key);
       foreach(var k in new[]{Scan.Stem(key)}){
         if(!index.ContainsKey(k))index[k]=new();
         index[k].Add(row);
       }
     }
     yield return 0;
   }
   emoteCount=emotes.Count;
 }
 (Guid,string) Collection(){
   var player=objects.LocalPlayer??throw new InvalidOperationException("未登录");
   var c=pi.GetIpcSubscriber<int,(bool,bool,(Guid,string))>("Penumbra.GetCollectionForObject.V5").InvokeFunc(player.ObjectIndex);
   if(!c.Item1)throw new InvalidOperationException();
   return c.Item3;
 }
 readonly Scan.Index modIndex=new();
 void Start(){
   if(!loaded||scan!=null)return;
   Volatile.Write(ref filesChanged,0);
   if(Interlocked.Exchange(ref invalidateAll,0)!=0)modIndex.InvalidateAll();
   while(invalidatedFiles.TryDequeue(out var path))modIndex.Invalidate(path);
   InvalidateEffects();hits.Clear();active.Clear();building.Clear();pending.Clear();unknown=0;
   (current,collection)=Collection();
   root=pi.GetIpcSubscriber<string>("Penumbra.GetModDirectory").InvokeFunc();
   if(!Path.IsPathRooted(root)||!Directory.Exists(root))throw new IOException();
   WatchMods();
   mods=new(pi.GetIpcSubscriber<Dictionary<string,string>>("Penumbra.GetModList").InvokeFunc(),StringComparer.OrdinalIgnoreCase);
   var dirs=mods.Keys.ToArray();var token=stop.Token;
   var ids=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   incomingIds=ids;
   var directory=root;
   var store=profile.Test?Directory.GetParent(profile.Folder).FullName:profile.Folder;
   scan=Task.Run(()=>Scan.SharedRead(directory,dirs,token,ids,modIndex,store),token);
   status="正在读取动作资源索引…";
 }
 HashSet<string> cache;
 readonly Dictionary<string,Scan.Winner> sources=new(StringComparer.OrdinalIgnoreCase);
 int noRank;
 bool first=true;
 Scan.Winner Source(string dir){
   if(sources.TryGetValue(dir,out var cached))return cached;
   if(!mods.TryGetValue(dir,out var name))return null;
   var ipc=pi.GetIpcSubscriber<Guid,string,string,bool,bool,int,
      (int,(bool Enabled,int Priority,Dictionary<string,List<string>> Options,bool Inherited,bool Temp)?)>("Penumbra.GetCurrentModSettingsWithTemp");
   var reply=ipc.InvokeFunc(current,dir,name,false,false,0);
   if(reply.Item2 is {} settings&&settings.Enabled)staging[dir]=Archive.Variant(settings.Options);
   if(reply.Item2 is {} enabledSettings)
     return sources[dir]=enabledSettings.Enabled?new Scan.Winner(dir,name,enabledSettings.Priority):null;
   noRank++;
   return sources[dir]=null;
 }
 readonly Dictionary<string,string> missed=new();
 bool saved;
 string issue="";
 readonly Dictionary<string,uint> items=new();
 readonly Dictionary<string,List<Scan.Winner>> ranked=new();
 readonly Dictionary<string,string[]> raw=new();
 readonly Dictionary<string,uint[]> mapped=new();
 void Compare(){
   items.Clear();ranked.Clear();raw.Clear();issue="";
   try{
     var dict=pi.GetIpcSubscriber<Guid,Dictionary<string,object>>("Penumbra.GetChangedItemsForCollection").InvokeFunc(current);
     foreach(var x in dict){
       if(x.Key.StartsWith("情感动作：表情："))continue;
       if(x.Value is Emote em){
         if(Scan.Facial(em.Name.ExtractText()))continue;
         var alias=rows.FirstOrDefault(r=>r.Cmd=="/changepose");
         items[x.Key]=alias!=null&&em.Name.ExtractText()==alias.Name?alias.Id:em.RowId;
       }
       else if(x.Key.StartsWith("情感动作："))items[x.Key]=rows.FirstOrDefault(r=>r.Name==x.Key[5..])?.Id??0;
     }
     var selected=pi.GetIpcSubscriber<byte,(Guid,string)?>("Penumbra.GetCollection").InvokeFunc(226);
     if(selected?.Item1!=current){issue="编辑合集与角色不同";return;}
     var check=pi.GetIpcSubscriber<Func<string,(string,string)[]>>("Penumbra.CheckCurrentChangedItemFunc").InvokeFunc();
     foreach(var (key,id) in items){
       var parts=check(key)??Array.Empty<(string,string)>();
       raw[key]=parts.Select(p=>p.Item1+" | "+p.Item2).ToArray();
       var options=ranked[key]=new();
       foreach(var (a,b) in parts){
         var dir=a!=null&&mods.ContainsKey(a)?a:b;
         if(dir!=null&&Source(dir) is {} win)options.Add(win);
       }
     }
     if(pi.GetIpcSubscriber<byte,(Guid,string)?>("Penumbra.GetCollection").InvokeFunc(226)?.Item1!=current){issue="合集切换中";return;}
     if(items.Count>0&&items.Values.All(id=>id!=0)&&ranked.Values.All(v=>v.Count>0))building.Clear();
     foreach(var (key,id) in items){
       if(id==0||ranked[key].Count==0)continue;
       building.Remove(id);
       foreach(var win in ranked[key])if(!Ignored(win.Dir))Scan.Pick(building,id,win);
     }
   }catch(Exception e){issue=e.GetType().Name+": "+e.Message;}
 }
 void Audit(){saved=true;}
 void Prepare(bool refresh=false){
   missed.Clear();mapped.Clear();
   staging.Clear();sources.Clear();noRank=0;building.Clear();unknown=0;
   if(refresh){
     Compare();
     if(issue==""&&items.Count>0&&items.Values.All(id=>id!=0)&&ranked.Values.All(v=>v.Count>0)){
       if(!hits.OrderBy(x=>x.Key).SequenceEqual(building.OrderBy(x=>x.Key)))dirty=true;
       Publish();ReadModFolders();
       next=DateTime.UtcNow.AddMilliseconds(15000+Random.Shared.Next(1100));
       status=$"{collection} · 显示 {hits.Count} 个动作（排除前 {items.Count}） · 优先级异常 {noRank} · 读取异常 {errors}";
       return;
     }
     building.Clear();
   }
   foreach(var path in cache){
     var stem=Scan.Stem(path);
     if(index.ContainsKey(stem)||stem.Contains("emote/"))pending.Enqueue(path);
   }
 }
 void Resolve(){
   if(Collection().Item1!=current){InvalidateEffects();hits.Clear();active.Clear();pending.Clear();status="合集变更，请重新识别";next=DateTime.UtcNow;return;}
   var resolver=pi.GetIpcSubscriber<string,int,string>("Penumbra.ResolveGameObjectPath");
   long budget=System.Diagnostics.Stopwatch.GetTimestamp();
   for(int i=0;i<20&&(i==0||System.Diagnostics.Stopwatch.GetElapsedTime(budget).TotalMilliseconds<1.5)&&pending.TryDequeue(out var path);i++){
     var dst=resolver.InvokeFunc(path,objects.LocalPlayer.ObjectIndex);
     if(string.IsNullOrEmpty(dst)||string.Equals(dst,path,StringComparison.OrdinalIgnoreCase))continue;
     var stem=Scan.Stem(path);
     if(!index.TryGetValue(stem,out var list)){
       var slash=stem.LastIndexOf('_');
       if(slash<0||!(stem.EndsWith("_start")||stem.EndsWith("_loop")||stem.EndsWith("_end"))||
          !index.TryGetValue(stem[..slash],out list)){missed[path]=Path.IsPathFullyQualified(dst)?Path.GetRelativePath(root,dst).Split(Path.DirectorySeparatorChar)[0]:"swap";unknown++;continue;}
     }
     if(!Path.IsPathFullyQualified(dst)){missed[path]=Path.IsPathFullyQualified(dst)?Path.GetRelativePath(root,dst).Split(Path.DirectorySeparatorChar)[0]:"swap";unknown++;continue;}
     var dir=Path.GetRelativePath(root,dst).Split(Path.DirectorySeparatorChar)[0];
     var winner=Source(dir);
     if(winner==null){missed[path]=Path.IsPathFullyQualified(dst)?Path.GetRelativePath(root,dst).Split(Path.DirectorySeparatorChar)[0]:"swap";unknown++;continue;}
     if(Ignored(dir))continue;
     if(!saved)mapped[path]=list.Select(r=>r.Id).ToArray();
     foreach(var row in list)Scan.Pick(building,row.Id,winner);
   }
   if(pending.Count==0){
     Compare();
     if(!hits.OrderBy(x=>x.Key).SequenceEqual(building.OrderBy(x=>x.Key)))dirty=true;
     Publish();ReadModFolders();Audit();
   }
   status=pending.Count>0?$"还需核对 {pending.Count} 个资源":$"{collection}  ·  {hits.Count} 个动作有替换  ·  索引 {cache.Count}  ·  未匹配 {unknown}  ·  优先级异常 {noRank}  ·  读取异常 {errors}  {issue}";
   next=DateTime.UtcNow.AddMilliseconds(15000+Random.Shared.Next(1100));
 }
 void Tick(){
   try{
     if(!Load())return;
     if(IndexChanged&&scan==null){
       if(refs.Count!=0)InvalidateEffects();
       if(auto&&Environment.TickCount64-Interlocked.Read(ref changeAt)>850)Start();
       return;
     }
     FolderTick();
     if(first&&objects.LocalPlayer!=null){first=false;SnapshotEffects();Start();return;}
     if(scan!=null){
       if(!scan.IsCompleted)return;
       (cache,errors)=scan.GetAwaiter().GetResult();scan=null;
       identifiers=incomingIds;RebuildSources();
       Prepare();
     }else if(pending.Count==0){
       if(!auto||DateTime.UtcNow<next||cache==null)return;
       if(Collection().Item1!=current){Start();return;}
       var latest=pi.GetIpcSubscriber<Dictionary<string,string>>("Penumbra.GetModList").InvokeFunc();
       if(latest.Count!=mods.Count||latest.Any(m=>!mods.TryGetValue(m.Key,out var label)||label!=m.Value)){Start();return;}
       Prepare(true);
       if(pending.Count==0&&next>DateTime.UtcNow)return;
     }
     Resolve();
   }catch(Exception e){Fail(e);}
 }
 void Fail(Exception e){
   InvalidateEffects();hits.Clear();active.Clear();pending.Clear();scan=null;cache=null;next=DateTime.MaxValue;
   status="请检查登录状态和 Penumbra："+e.GetType().Name;
 }
 Dictionary<string,string> identifiers=new(StringComparer.OrdinalIgnoreCase),incomingIds;
 string query="";
 (string Dir,string Name,string Key)[] catalog=Array.Empty<(string,string,string)>();
 string ModKey(string dir)=>identifiers.GetValueOrDefault(dir)??"dir:"+dir.ToLowerInvariant();
 bool Ignored(string dir)=>cfg.Excluded.ContainsKey(ModKey(dir));
 void RebuildSources(){
   catalog=mods.Select(x=>(Dir:x.Key,Name:x.Value,Key:ModKey(x.Key))).OrderBy(x=>x.Name).ToArray();
 }
 void SetExcluded(string key,string name,bool exclude){
   if(exclude)cfg.Excluded[key]=name;else cfg.Excluded.Remove(key);
   Save();dirty=true;
   refs.Clear();if(scan!=null)return;
   pending.Clear();hits.Clear();active.Clear();
   if(cache==null)return;
   try{
     if(Collection().Item1!=current){Start();return;}
     Prepare(true);
     if(pending.Count>0)status="正在重新核对来源…";
   }catch(Exception e){Fail(e);}
 }
 void ExclusionTab(){
   if(page!="Mod 排除")return;
   {
     ImGui.TextWrapped("只影响共鸣的动作列表与分享，不修改 Penumbra。排除后按剩余来源的优先级重新选择。");
     ImGui.Separator();
     ImGui.TextUnformatted($"已排除：{cfg.Excluded.Count}");
     foreach(var pair in cfg.Excluded.ToArray()){
       ImGui.PushID(pair.Key);
       if(ImGui.Button("恢复"))SetExcluded(pair.Key,pair.Value,false);
       ImGui.SameLine();ImGui.TextWrapped(pair.Value.Replace("%","%%"));
       ImGui.PopID();
     }
     ImGui.Separator();
     if(scan!=null){ImGui.TextUnformatted("正在读取 Mod 清单…");return;}
     ImGui.InputTextWithHint("查找","输入 Mod 名称或目录名",ref query,160);
     if(string.IsNullOrWhiteSpace(query)){ImGui.TextUnformatted("也可在动作详情中一键排除来源。");return;}
     int found=0;
     foreach(var entry in catalog){
       if(cfg.Excluded.ContainsKey(entry.Key)||!(entry.Name.Contains(query,StringComparison.OrdinalIgnoreCase)||entry.Dir.Contains(query,StringComparison.OrdinalIgnoreCase)))continue;
       if(++found>40){ImGui.TextUnformatted("仅列出前 40 项，请缩小搜索范围。");break;}
       ImGui.PushID(entry.Dir);
       if(ImGui.Button("排除"))SetExcluded(entry.Key,entry.Name,true);
       ImGui.SameLine();ImGui.TextWrapped(entry.Name.Replace("%","%%"));
       ImGui.TextDisabled(entry.Dir.Replace("%","%%"));ImGui.PopID();
     }
     if(found==0)ImGui.TextUnformatted("没有符合条件的未排除 Mod。");
   }
 }
 List<(ActionRow Row,string Label,string Note,string GroupKey,string Folder,int Priority,string Dir,string Name)> lastResults;
 string lastSearch;
 bool lastStars;
 void Draw(){
   if(disposed)return;
   if(conflict||LegacyHold||objects.LocalPlayer==null){CancelSpeech();}
   if(Live&&!conflict)Tick();
   RefreshSources();
   NetworkTick();
   DrawApproval46();
   SaveView(false);if(!open)return;
   using var theme = new VioletTheme();
   ImGui.SetNextWindowSize(new System.Numerics.Vector2(900,640),ImGuiCond.FirstUseEver);
   var visible=ImGui.Begin($"共鸣   /   Resonance {typeof(Plugin).Assembly.GetName().Version.ToString()} · {(profile.Test?"独立档":"主档")}###Resonance",ref open);
   try{
     if(!visible)return;
     ImGui.BeginDisabled(cfg.Paused&&(conflict||LegacyHold));
     if(ImGui.Button(cfg.Paused?"启动###master":"关闭###master")){
       if(cfg.Paused)StartService();else Halt();
     }
     ImGui.EndDisabled();
     ImGui.SameLine();
     if(ImGui.Button(compact?"展开":"小窗")){
       compact=!compact;ImGui.SetWindowSize(compact?new System.Numerics.Vector2(470,410):new System.Numerics.Vector2(960,680));
     }
     ImGui.SameLine();
     if(cfg.Paused&&listen){Accent(ListeningActive?"本地监听中 · 配对关闭":"监听待就绪 · 配对关闭");ImGui.SameLine();if(ImGui.SmallButton("停止监听")){ListenOff();cfg.LocalListen41=cfg.ListenByDefault=cfg.ListenOffline41=false;Save();}}
     else if(cfg.Paused)ImGui.TextDisabled("已关闭 · 本地浏览");
     else Accent((ListeningActive?"监听中  ·  ":"")+netStatus);
     DrawOnline45();
     if(conflict)Wrap("角色与绑定不符，请检查服务器页。");
     if(LegacyHold)Wrap("旧档案有限制项，为避免扩大权限已停用互动。请回退旧版核对授权。");
     if(remoteNote!=""&&Environment.TickCount64<noteUntil)Wrap(remoteNote);
     RoutineBanner();
     DrawTell();
     ImGui.Separator();
     if(!loaded){Wrap(status);return;}
     Navigation();
     ImGui.BeginChild("work:"+page,System.Numerics.Vector2.Zero,false);
     try{
     if(section>=4)Segments(sub[section],sub[section]);
     if(page=="操作记录")Activity();
     if(page=="发言控制")TellControls();
     if(page=="外观"||page=="体型")StyleBar();
     Friends();

     if(page=="动作库"){
       if(ImGui.Button("重新识别")&&scan==null)try{Start();}catch(Exception e){Fail(e);}
       ImGui.SameLine();ImGui.Checkbox("定时核对",ref auto);

       ImGui.SameLine();ImGui.Checkbox("仅收藏",ref onlyStars);
       ImGui.SameLine();ImGui.Checkbox("最近播放",ref onlyRecent);
       ImGui.SameLine();ImGui.Checkbox("仅已共享",ref sharedActions);
       if(playNote!="")Wrap(playNote);
       if(ImGui.CollapsingHeader("识别详情"))Wrap(status);
       SearchLine("动作、指令、Mod、目录、选项或备注",ref search);
       ImGui.Separator();
       if(IndexChanged){Wrap("Mod 已变化，等待重新识别。");return;}
       bool available=sharedActions&&ActionShared();
       if(onlyRecent){RecentList();return;}
       if(lastShared!=(sharedActions,available)||lastResults==null||lastSearch!=search||lastStars!=onlyStars){
       lastShared=(sharedActions,available);lastSearch=search;lastStars=onlyStars;var found=lastResults=new();
       foreach(var row in rows.OrderByDescending(r=>cfg.Stars.Contains(r.Id.ToString()))){
         if(sharedActions&&!available)continue;
         var id=row.Id.ToString();
         var note=cfg.Notes.GetValueOrDefault(id,"");
         var star=cfg.Stars.Contains(id);
         if((onlyStars&&!star)||!hits.TryGetValue(row.Id,out var winner))continue;
         var label=row.Name+"   "+(row.Cmd.Length==0?"（无独立指令）":row.Cmd);
         if(!active.TryGetValue(row.Id,out var slot)||sharedActions&&!CanDirect(row))continue;
         var folder=modFolders.GetValueOrDefault(winner.Dir,"");
         if(!(folder+" "+winner.Name+" "+label+" "+note+" "+slot.Options).Contains(search,StringComparison.OrdinalIgnoreCase))continue;
         found.Add((row,label,note,row.Id+":"+slot.Mod,folder,winner.Priority,winner.Dir,winner.Name));
       }
       }
       Browse("action",gestures,lastResults,x=>x.GroupKey,x=>x.Folder,item=>{
         var row=item.Row;var label=item.Label;var note=item.Note;var id=row.Id.ToString();
         var star=cfg.Stars.Contains(id);
         if(!active.TryGetValue(row.Id,out var slot))return;
         Wrap(item.Name);
         DirectBox(row);ImGui.SameLine();
         ImGui.BeginDisabled(row.Cmd.Length==0||Blocked||running!=null||queued!=null||Environment.TickCount64<nextPlay);
         if(ImGui.SmallButton("播放"))PlayGameEmote(row.Cmd,row.Name,out playNote);
         ImGui.EndDisabled();ImGui.SameLine();
         bool details=ImGui.TreeNode("详情##expand");ImGui.SameLine();Wrap(label);
         if(details){
           if(!string.IsNullOrWhiteSpace(slot.Options))Wrap("当前选项："+slot.Options);
           if(ImGui.Checkbox("收藏",ref star)){if(star)cfg.Stars.Add(id);else cfg.Stars.Remove(id);Save();}
           if(ImGui.InputText("通用备注",ref note,256)){cfg.Notes[id]=note;lastResults=null;}
           if(ImGui.IsItemDeactivatedAfterEdit())Save();
           ImGui.TextUnformatted("显示来源优先级："+item.Priority);
           if(ImGui.Button("排除此 Mod 的全部动作"))SetExcluded(ModKey(item.Dir),item.Name,true);
           ImGui.TextUnformatted(string.Join(", ",row.Keys));
           ImGui.TreePop();
         }
       });

     }
     ExclusionTab();
     AppearanceTab();
     BodyTab();
     ShortcutsTab();
     RoutineTab();
     ServerTab();

     }finally{ImGui.EndChild();}
   }finally{ImGui.End();}
 }
}
