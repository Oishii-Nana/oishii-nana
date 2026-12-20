using System;
using System.Linq;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 readonly IChatGui chat;
 Shortcut draft=new();
 string editing="",ruleMessage="",person="",removeRule="";
 bool listen;
 bool localServer=>!cfg.Paused;
 readonly ITargetManager targets;
 readonly EmoteLookup emotes=new();
 int emoteCount;
 string prefix="",tellStatus="",addStatus="";
 record Incoming(string Sender,string Rule,string Name,string Command,long Until,string Design=null,bool Body=false,Routine Chain=null,uint World=0);
 Incoming tell;
 readonly IFramework framework;
 record PlayRequest(Incoming Request,ulong Player,long Deadline);
 PlayRequest queued;
 long nextPlay;
 readonly System.Collections.Generic.Dictionary<string,ushort[]> playable=new();
 ushort[] PlayIds(string command){
   if(!loaded)return Array.Empty<ushort>();
   var entry=emotes.ForPlayback(command);
   if(entry==null)return Array.Empty<ushort>();
   if(playable.TryGetValue(entry.Command,out var found))return found;
   return playable[entry.Command]=rows.Where(x=>x.Cmd==entry.Command&&x.Id>0&&x.Id<=ushort.MaxValue)
              .Select(x=>(ushort)x.Id).Distinct().ToArray();
 }
 void Dispatch(Incoming request){
   if(request==null)return;
   if(running!=null){tellStatus="已有组合运行中";return;}
   if(request.Chain==null&&request.Design==null&&emotes.ForPlayback(request.Command)==null){
     if(request.Rule!=null)tell=request;
     else tellStatus="动作指令不明确，未播放";
     return;
   }
   var now=Environment.TickCount64;
   if(queued!=null||now<nextPlay){tellStatus="动作间隔不足 1 秒，已忽略";return;}
   if(objects.LocalPlayer is not {} player)return;
   queued=new(request,player.GameObjectId,now+1000);
 }
 // Only local Emote sheet IDs reach the game. Never dispatch chat text as a command.
 unsafe void PlayPending(IFramework _){
   if(disposed)return;
   IdentityTick();
   if(Blocked){tell=null;queued=null;if(running!=null)EndRoutine("战斗、读图或过场，已停止");}
   RoutineTick();
   ProcessPeerRequest();
   if(queued is not {} item)return;
   queued=null;
   var t=item.Request;
   if(!ListeningActive||Blocked||!MayTell(t.Sender,t.World)||!AllowedTell(t)||
      objects.LocalPlayer?.GameObjectId!=item.Player||Environment.TickCount64>=t.Until||Environment.TickCount64>item.Deadline||
      (t.Rule!=null&&!cfg.Shortcuts.Any(r=>r.Id==t.Rule&&r.Enabled&&r.Command==t.Command))){
     tellStatus="动作请求已失效";return;
   }
   try{
     if(t.Chain!=null&&(!cfg.Routines.Contains(t.Chain))){tellStatus="组合权限已失效";return;}
     Log("频道请求 · "+t.Sender);
     if(t.Design!=null){if(t.Body)SpeechBody(t.Design);else SpeechDesign(t.Design);return;}
     if(t.Chain!=null){StartRoutine(t.Chain,t.Sender,null,t.World);return;}
     PlayGameEmote(t.Command,t.Name,out tellStatus);
   }catch(Exception ex){tellStatus="动作调用失败："+ex.GetType().Name;}
 }
 unsafe bool PlayGameEmote(string command,string name,out string message){
     var ids=PlayIds(command);
     if(Blocked){message="当前状态不能播放";return false;}
     if(ids.Length==0){message="没有对应的游戏动作";return false;}
     var manager=FFXIVClientStructs.FFXIV.Client.Game.Control.EmoteManager.Instance();
     var ui=FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
     if(manager==null||ui==null){message="动作服务尚未就绪";return false;}
     ushort chosen=0;
     foreach(var id in ids){
       if(!ui->IsEmoteUnlocked(id)||!manager->CanExecuteEmote(id))continue;
       if(chosen!=0){message="匹配到多个可用动作，未播放";return false;}
       chosen=id;
     }
     if(chosen==0){message="动作未解锁或当前状态不允许："+name;return false;}
     nextPlay=Environment.TickCount64+1000;
     var ok=manager->ExecuteEmote(chosen);
     if(ok){RecentAction(chosen);Log("播放 · "+name);}
     message=ok?"已执行："+name:"游戏未接受动作："+name;
     return ok;
 }
 string SelectedPlayer(){
   try{
     if(targets.Target is not Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter p||
       objects.LocalPlayer is not {} me||p.GameObjectId==me.GameObjectId||!p.HomeWorld.IsValid)return null;
     return Shortcut.Character(p.Name.TextValue,p.HomeWorld.Value.Name.ExtractText());
   }catch{return null;}
 }
 void AddPerson(string key){
   if(key==null){addStatus="请选择其他玩家，或输入 角色名@原始服务器名";return;}
   if(!cfg.TellList.Add(key)){addStatus=key+" 已在白名单中";return;}
   Save();addStatus="已添加："+key;
 }
 Incoming ResolveTell(string who,string body,out string statusText){
   var arg=EmoteLookup.Read(cfg.TellPrefix,cfg.ExtraWords,body);
   if(arg==null){statusText="格式不符：请发送 关键词 空格 动作名称";return null;}
   var until=Environment.TickCount64+30000;
   if(Routine.Retired(arg)){statusText="不支持的口令";return null;}
   if(Routine.ParseRequest(arg,out var label)){
     var chain=Routine.Find(cfg.Routines,label,false);
     if(chain==null){statusText="组合不存在或重名";return null;}
     statusText="命中"+chain.Kind+"："+label;
     return new(who,null,label,"",until,Chain:chain);
   }
   if(DesignKeys.ParseBody(arg,out var bodyKey)){
     if(bodyKey==""){statusText="请指定c+ 名称";return null;}
     statusText="c+ 请求："+bodyKey;
     return new(who,null,bodyKey,"",until,bodyKey,true);
   }
   if(DesignKeys.Parse(arg,out var key)){
     if(key==""){statusText="请指定gla 名称";return null;}
     statusText="gla 请求："+key;
     return new(who,null,key,"",until,key);
   }
   var game=emotes.Find(arg);
   if(game!=null){
     statusText="命中游戏动作："+game.Name;
     return new(who,null,game.Name,game.Command,until);
   }
   var rule=cfg.Shortcuts.FirstOrDefault(r=>r.Matches(arg));
   if(rule!=null){
     statusText="命中自定义规则："+rule.Name;
     return new(who,rule.Id,rule.Name,rule.Command,until);
   }
   statusText="未找到唯一可用的游戏动作或已启用的规则";
   return null;
 }
 void HandledTell(IChatMessage msg){
   if(ListeningActive&&Selected(msg.LogKind))
     tellStatus="频道已被其他处理器拦截，未触发";
 }
 void OnTell(IChatMessage msg){
   if(msg.SourceKind is not (XivChatRelationKind.None or XivChatRelationKind.PartyMember or XivChatRelationKind.AllianceMember or XivChatRelationKind.OtherPlayer))return;
   if(disposed||!ListeningActive||Blocked||!Selected(msg.LogKind))return;
   try{
     var body=msg.OriginalMessage.ExtractText();
     if(EmoteLookup.Read(cfg.TellPrefix,cfg.ExtraWords,body)==null)return;
     var players=Dalamud.Game.Text.SeStringHandling.SeString.Parse(msg.OriginalSender.Data.Span).Payloads.OfType<PlayerPayload>().ToArray();
     if(players.Length!=1){tellStatus="无法确认频道角色身份，已忽略";return;}
     var p=players[0];
     var who=Shortcut.Character(p.PlayerName,p.World.Value.Name.ExtractText());
     if(!MayTell(who,p.World.RowId)){tellStatus="未能确认发送者符合当前频道范围";return;}
     if(Duplicate(who,body,msg.Timestamp))return;
     var request=ResolveTell(who,body,out tellStatus);
     if(request!=null&&request.Chain==null&&request.Design==null&&emotes.ForPlayback(request.Command)==null&&tell?.Until>Environment.TickCount64){
       tellStatus="已有自定义指令待复制";return;
     }
     if(request!=null&&(Blocked||!AllowedTell(request))){tellStatus="当前状态或范围不允许";Log(who+" · "+tellStatus);return;}
     if(request!=null)Dispatch(request with {World=p.World.RowId});
   }catch{tellStatus="无法读取频道身份或正文，未触发";}
 }
 void DrawTell(){
   if(tell is not {} t)return;
   if(!ListeningActive||!MayTell(t.Sender,t.World)||!AllowedTell(t)||Blocked||t.Until<=Environment.TickCount64||
      (t.Rule!=null&&!cfg.Shortcuts.Any(x=>x.Id==t.Rule&&x.Enabled&&x.Command==t.Command))){
     tell=null;tellStatus="请求已失效";return;
   }
   Wrap(t.Sender+" 频道请求："+t.Name+" → "+t.Command);
   if(ImGui.Button("复制本地指令##tell")){ImGui.SetClipboardText(t.Command);tell=null;tellStatus="已复制，请手动发送";}
   ImGui.SameLine();if(ImGui.Button("拒绝##tell")){tell=null;tellStatus="已拒绝";}
 }
 void TellControls(){
   Accent("关键词 · 空格分隔，首个用于复制口令");
   ImGui.SetNextItemWidth(Math.Max(130,ImGui.GetContentRegionAvail().X-120));
   if(ImGui.InputTextWithHint("##prefix","自己设置关键词",ref prefix,1050)){CancelSpeech();tellStatus="";}
   ImGui.SameLine();
   if(ImGui.Button("保存关键词")){
     var words=EmoteLookup.Words(prefix);
     if(words.Length>0){
       prefix=string.Join(" ",words);cfg.ExtraWords=words.Skip(1).ToArray();cfg.TellPrefix=words[0];CancelSpeech();Save();tellStatus=ListeningActive?"已保存，监听已开启":"已保存，请检查监听开关和范围";
     }else tellStatus="最多 8 个关键词，每个 1～32 字";
   }
   var valid=EmoteLookup.ValidPrefix(cfg.TellPrefix)&&string.Join(" ",new[]{cfg.TellPrefix}.Concat(cfg.ExtraWords))==prefix;
   if(valid)ImGui.TextUnformatted("频道格式："+cfg.TellPrefix+" 挥手  （关键词和动作之间留空格）");
   MapSwitch();
   ChannelControls(valid);
   ImGui.Separator();AccessLists();
   if(tellStatus!="" )Wrap(tellStatus);
 }
 void Revoke(string id){
   foreach(var g in cfg.Shares.Values.Concat(cfg.Services.Values.SelectMany(a=>a.Shares.Values))){g.Remove("v:"+id);g.Remove("r:"+id);}
   foreach(var k in refs.Keys.Where(k=>k.EndsWith(":"+id)).ToArray())refs.Remove(k);
   if(tell?.Rule==id)tell=null;if(queued?.Request.Rule==id)queued=null;
   dirty=true;
 }
 void RuleCategory(){
   var current=Shortcut.CategoryLabel(draft.Category);
   if(!ImGui.BeginCombo("分类",current==""?"未分类":current))return;
   try{
     var options=Shortcut.CategoryOptions(cfg.Shortcuts,current);
     foreach(var value in options){
       if(ImGui.Selectable(value==""?"未分类":value,current==value))draft.Category=value;
     }
   }finally{ImGui.EndCombo();}
 }
 void ShortcutsTab(){
   if(page!="转义指令")return;
   {
     Accent("自定义转义");
     Wrap("游戏动作优先。自定义规则只匹配关键词后的部分，启用后参与发言匹配。");
     if(ImGui.Button("保存示例：你好 → /wave（启用后可发言触发）")){
       if(cfg.Shortcuts.Any(x=>x.Pattern=="你好|挥手"))ruleMessage="已有示例，请直接编辑";
       else if(cfg.Shortcuts.Count>=64)ruleMessage="最多 64 条规则";
       else{cfg.Shortcuts.Add(Shortcut.Example());SnapshotEffects();Save();ruleMessage="示例已保存，启用后可发言触发";}
     }
     ImGui.InputText("名称",ref draft.Name,48);
     RuleCategory();
     ImGui.InputText("效果说明",ref draft.Description,128);
     ImGui.InputTextWithHint("触发词","多个关键词用 | 分隔，整句匹配",ref draft.Pattern,192);
     ImGui.InputTextWithHint("本地指令","例如 /wave，仅手动复制",ref draft.Command,256);
     ImGui.Checkbox("正则",ref draft.RegexMode);ImGui.SameLine();

     ImGui.Checkbox("启用",ref draft.Enabled);
     if(ImGui.Button(editing==""?"新增规则":"保存并重置该规则授权")){
       draft.Name=draft.Name.Trim();draft.Command=draft.Command.Trim();
       ruleMessage=draft.Validate();
       if(ruleMessage==""){
         var i=cfg.Shortcuts.FindIndex(r=>r.Id==editing);
         if(i<0&&cfg.Shortcuts.Count>=64)ruleMessage="最多 64 条规则";
         else{
           draft.Id="s"+Guid.NewGuid().ToString("N");
           if(i>=0){Revoke(editing);cfg.Shortcuts[i]=draft;}else cfg.Shortcuts.Add(draft);
           draft=new();editing="";SnapshotEffects();Save();dirty=true;ruleMessage="已保存，发言按启用状态匹配";
         }
       }
     }
     ImGui.SameLine();if(ImGui.Button("清空编辑")){draft=new();editing="";ruleMessage="";}
     if(ruleMessage!="")Wrap(ruleMessage);
     ImGui.Separator();
     Wrap("好友能否查看和执行本类内容，由好友页的五类控制权限统一管理。触发词与本地指令不共享。");
     foreach(var r in cfg.Shortcuts.ToArray()){
       ImGui.PushID(r.Id);
       ImGui.Separator();Wrap((r.Enabled?"":"[停用] ")+r.PublicLabel());
       if(!CurrentEffect(r.Id))Wrap("动作来源未就绪或已变更；核对后编辑保存。");
       ImGui.SameLine();
       if(ImGui.Button("编辑")){editing=r.Id;draft=r.Draft();ruleMessage="正在编辑："+r.Name;}
       ImGui.SameLine();if(ImGui.Button("复制"))ImGui.SetClipboardText(r.Command);
       ImGui.SameLine();if(ImGui.Button("上移")){
         int i=cfg.Shortcuts.IndexOf(r);
         if(i>0){cfg.Shortcuts.RemoveAt(i);cfg.Shortcuts.Insert(i-1,r);Save();}
       }
       ImGui.SameLine();if(ImGui.Button(removeRule==r.Id?"确认删除":"删除")){
         if(removeRule==r.Id){Revoke(r.Id);cfg.Shortcuts.Remove(r);if(editing==r.Id){editing="";draft=new();}Save();}
         else removeRule=r.Id;
       }
       ImGui.PopID();
     }
   }
 }
}
