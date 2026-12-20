using System;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Resonance.Shared;
namespace Resonance.Client;
public sealed partial class Plugin {
 string chosenLink="",confirmPeer="";
 bool onlineOnly;
 static readonly string[] categories={"动作","gla","c+","转义","组合"};
 static string Category(Card c)=>PanelPolicy.Category(c.id,c.name);
 static void Accent(string text){
   ImGui.PushStyleColor(ImGuiCol.Text,new Vector4( .81f,.71f,1f,1));
   ImGui.TextUnformatted(text);ImGui.PopStyleColor();
 }
 void PairTools(){
   if(state==null||cfg.Paused){Wrap("请先点击左上角启动。频道设置无需连接。");return;}
   if(ImGui.Button("复制我的 UID"))ImGui.SetClipboardText(state.uid);
   if(ImGui.GetContentRegionAvail().X>ImGui.GetFontSize()*25)ImGui.SameLine();ImGui.SetNextItemWidth(Math.Min(155,ImGui.GetContentRegionAvail().X));
   ImGui.InputTextWithHint("##uid","对方 UID",ref target,16);
   if(ImGui.GetContentRegionAvail().X>ImGui.GetFontSize()*15)ImGui.SameLine();
   var idText=target.Trim().ToUpperInvariant();
   var problem=ServiceAddress.UidError(idText,state.uid);
   if(problem==""&&state.friends.Any(x=>x.uid==idText))problem="已经是好友，无需重复申请。";
   if(problem==""&&state.incoming.Contains(idText))problem="对方已经发来申请，请在下方确认。";
   ImGui.BeginDisabled(UserBusy);
   ImGui.BeginDisabled(problem!="");
   if(ImGui.Button("发送申请"))Submit("invite",idText);
   ImGui.EndDisabled();
   if(target.Length>0&&problem!="")Wrap(problem);
   foreach(var id in state.blocked)if(ImGui.Button("取消拉黑 "+id))Submit("unblock",id);
   ImGui.EndDisabled();
 }
 void ServerTab(){
   if(page!="服务器")return;
   {
     var overview=cfg.Paused?"已关闭":state!=null?"已连接":localServer?"连接中或等待重试":"未连接";
     Accent((profile.Test?"独立档":"主档")+"  ·  "+overview);
     Dependencies();
     Binding();
   }
 }
 void PairingTab(){
   {
     PairTools();
     if(state!=null&&!cfg.Paused){
       ImGui.BeginDisabled(UserBusy);
       foreach(var uid in state.incoming){
         ImGui.TextUnformatted("配对申请 "+uid);ImGui.SameLine();
         if(ImGui.Button("同意##"+uid))Submit("accept",uid);
         ImGui.SameLine();if(ImGui.Button("拒绝##"+uid))Submit("reject",uid);
       }
       ImGui.EndDisabled();
     }
     if(result!="")Wrap(result);
     ImGui.Separator();
   }
 }
 Peer[] filtered,source;
 (string,bool) filterKey;
 void Friends(){
   if(page!="好友")return;
   {
     var overview=cfg.Paused?"已关闭":state!=null?"已连接":localServer?"连接中或等待重试":"未连接";
     Accent((profile.Test?"独立档":"主档")+"  ·  "+overview);
     if(cfg.Paused||state==null){Wrap(cfg.Paused?"点击左上角「启动」连接好友。":netStatus);return;}
     Accent("我的 UID   "+state.uid+"     "+state.friends.Count(f=>f.online)+" 人在线");
     PairingTab();
     ImGui.Separator();
     var all=state.friends;
     if(all.Length==0){Wrap("还没有配对好友。在上方输入对方 UID。");return;}
     string Title(Peer p)=>FriendTitle(p);
     var key=(friendQuery,onlineOnly);
     if(source!=all||filterKey!=key||filtered==null){
       source=all;filterKey=key;
       filtered=all.Where(f=>(!onlineOnly||f.online)&&(f.uid+" "+Title(f)+" "+AutoId(f)).Contains(friendQuery,StringComparison.OrdinalIgnoreCase))
         .OrderByDescending(p=>p.online).ThenBy(p=>p.uid).ToArray();
     }
     var list=filtered;
     float width=ImGui.GetContentRegionAvail().X;
     bool wide=width>=Math.Max(560,ImGui.GetFontSize()*33);
     ImGui.BeginChild("peers",new Vector2(wide?Math.Clamp(width*.28f,165,260):0,wide?Math.Max(220,ImGui.GetContentRegionAvail().Y):140),true);
     try{
       ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##friends","搜索好友 / UID",ref friendQuery,64);
       ImGui.Checkbox("仅在线",ref onlineOnly);
       foreach(var p in list){
         ImGui.PushID(p.link);
         string note=Title(p).Replace("#","＃");
         string status=Account.Muted.Contains(p.link)?"暂停":p.online?(p.busy==true?"忙碌":p.busy==false?"可互动":"在线"):"离线";
         if(ImGui.Selectable(status+"   "+(note==""?p.uid:note)+"###peer",chosenLink==p.link)){
           chosenLink=p.link;actionQuery=confirmPeer="";
         }
         if(ImGui.IsItemHovered())ImGui.SetTooltip((note+" · "+p.uid).Replace("%","%%"));
         ImGui.PopID();
       }
     }finally{ImGui.EndChild();}
     if(wide)ImGui.SameLine();
     ImGui.BeginChild("operations",new Vector2(0,Math.Max(250,ImGui.GetContentRegionAvail().Y)),true);
     try{
       var f=list.FirstOrDefault(x=>x.link==chosenLink)??list.FirstOrDefault();
       if(f==null){Wrap("没有匹配的好友");return;}
       chosenLink=f.link;
       var title=Title(f);var gameId=AutoId(f);
       Wrap(title==f.uid?"UID "+f.uid:title+"   UID "+f.uid);
       if(gameId.Length>0&&title!=gameId)Wrap("游戏 ID："+gameId);
       if(gameId.Length==0&&f.online&&!Account.Muted.Contains(f.link))ImGui.TextDisabled(state.ids44?"暂未收到游戏 ID":"服务尚未支持独立游戏 ID，同地图共享仍可用");
       ImGui.PushID(f.link);
       try{
       if(RememberTree("好友管理","好友管理")){PeerSettings(f);ImGui.TreePop();}
       if(RememberTree("控制权限","控制权限")){PeerCategoryControls(f);ImGui.TreePop();}
       if(state==null)return;
       if(Account.Muted.Contains(f.link)){Wrap("你已暂停此好友。");return;}
       if(!f.online){Wrap("对方离线或已暂停，暂时不能操作。");return;}
       if(!PeerOK(f)){Wrap("对方身份或地图无法核验，已暂停好友控制。");return;}
       if(RememberTree("可控制内容","可控制内容")){Cards(f);ImGui.TreePop();}
       }finally{ImGui.PopID();}
     }finally{ImGui.EndChild();}
   }
 }
 readonly System.Collections.Generic.Dictionary<string,float[]> peerHeights=new();
 int peerWidth;
 Card[] cardSource;string cardQuery;System.Collections.Generic.Dictionary<string,Card[]> grouped;
 Card[] lastCards,validCards;
 void Cards(Peer f){
   if(lastCards!=f.cards){lastCards=f.cards;validCards=Array.FindAll(f.cards,c=>!string.IsNullOrEmpty(c.@ref)&&Category(c)!="双人");}
   var cards=validCards;
   QuickBar(f,cards);
   SearchLine("搜索公开项目",ref actionQuery);
   if(cards.Length>0&&ImGui.SmallButton("复制可用清单"))ImGui.SetClipboardText(string.Join("\n",cards.Select(c=>Category(c)+" · "+c.name)));
   ImGui.SameLine();ImGui.TextUnformatted("共 "+cards.Length+" 项");
   var info=f.pending!=null?"指令已发送":f.receipt switch{
     "declined"=>"对方已拒绝","started"=>"指令已执行或组合已启动","failed"=>"未执行，请检查权限或角色状态","handled"=>"指令已处理",_=>""};
   if(info!="")Wrap(info);
   if(!ReferenceEquals(cardSource,cards)||cardQuery!=actionQuery){
     grouped=categories.ToDictionary(k=>k,k=>cards.Where(c=>Category(c)==k&&c.name.Contains(actionQuery,StringComparison.OrdinalIgnoreCase)).ToArray());
     peerHeights.Clear();cardSource=cards;cardQuery=actionQuery;
   }
   int count=0;
   foreach(var kind in categories){
     var group=grouped[kind];
     count+=group.Length;
     if(!RememberTree($"{kind} · {group.Length} 项###peer-{kind}","cat:"+kind))continue;
     int width=(int)ImGui.GetContentRegionAvail().X;
     if(width!=peerWidth){peerWidth=width;peerHeights.Clear();}
     if(!peerHeights.TryGetValue(kind,out var heights))peerHeights[kind]=heights=new float[group.Length];
     float top=ImGui.GetScrollY(),bottom=top+ImGui.GetWindowHeight(),skip=0;
     void Pad(){if(skip>0){ImGui.Dummy(new Vector2(0,Math.Max(0,skip-ImGui.GetStyle().ItemSpacing.Y)));skip=0;}}
     for(int i=0;i<group.Length;i++){
       float y=ImGui.GetCursorPosY()+skip;
       float h=heights[i]>0?heights[i]:ImGui.GetFrameHeightWithSpacing()*1.2f;
       if(group.Length>60&&(y+h<top-150||y>bottom+150)){skip+=h;continue;}
       Pad();float start=ImGui.GetCursorPosY();
       var card=group[i];
       ImGui.Separator();ImGui.PushID(card.id);
       {Favorite(QuickKey(f,card));ImGui.SameLine();}
       PeerButton(f,card,kind switch{"动作"=>"播放","gla"=>"应用","c+"=>"切换","组合"=>"开始组合",_=>"执行"});
       ImGui.SameLine();Wrap(card.name);ImGui.PopID();
       heights[i]=ImGui.GetCursorPosY()-start;
     }
     Pad();
     ImGui.TreePop();
   }
   if(count==0)Wrap("没有符合条件的公开项目。");
 }
 void PeerSettings(Peer f){
   var note=Account.FriendNotes.GetValueOrDefault(f.link,"");
   if(ImGui.InputTextWithHint("备注",AutoId(f)==""?"留空使用游戏 ID":AutoId(f),ref note,128)){filtered=null;Account.FriendNotes[f.link]=note;}
   if(ImGui.IsItemDeactivatedAfterEdit())Save();
   bool muted=Account.Muted.Contains(f.link);
   if(ImGui.Checkbox("暂停配对",ref muted)){
     if(muted&&running?.Link==f.link)EndRoutine("好友已暂停");
     if(muted)Account.Muted.Add(f.link);else Account.Muted.Remove(f.link);
     Revoke46(f);Save();
   }
   ImGui.Separator();
   ImGui.BeginDisabled(UserBusy);
   foreach(var op in new[]{"remove","block"}){
     bool confirm=confirmPeer==op+f.link;
     if(ImGui.Button((confirm?"确认":"")+(op=="remove"?"解除配对":"拉黑"))){
       if(confirm){Submit(op,f.uid);confirmPeer="";}else confirmPeer=op+f.link;
     }
     if(op=="remove")ImGui.SameLine();
   }
   ImGui.EndDisabled();ImGui.Separator();
 }
 void Revoke46(Peer f){
   foreach(var key in refs.Keys.Where(k=>k.StartsWith(f.link+":",StringComparison.Ordinal)).ToArray())refs.Remove(key);
   if(approval46?.Link==f.link)approval46=null;
   dirty=true;
 }
 void PeerCategoryControls(Peer f){
   var denied=DeniedCategories(f);
   float gap=ImGui.GetStyle().ItemSpacing.X;
   float right=ImGui.GetCursorPosX()+ImGui.GetContentRegionAvail().X;
   void Fit(string text){
     float need=ImGui.GetFrameHeight()+ImGui.GetStyle().ItemInnerSpacing.X+ImGui.CalcTextSize(text).X;
     if(ImGui.GetItemRectMax().X+gap+need<=ImGui.GetWindowPos().X+right)ImGui.SameLine();
   }
   for(int i=0;i<categories.Length;i++){
     var name=categories[i];
     if(i>0)Fit(name);
     bool enabled=!denied.Contains(name);
     if(ImGui.Checkbox(name,ref enabled)){
       if(enabled)denied.Remove(name);else denied.Add(name);
       Revoke46(f);
       if(running?.Link==f.link)EndRoutine("好友类别权限已改变");
       Save();
     }
     if(ImGui.IsItemHovered())ImGui.SetTooltip("关闭后，对方看不到这类项目，旧请求也会失效。");
   }
   ImGui.Separator();
   bool confirm=NeedsApproval46(f);
   if(ImGui.Checkbox("需要我确认",ref confirm)){
     if(confirm)cfg.DirectLinks46.Remove(ModScope(f));else cfg.DirectLinks46.Add(ModScope(f));
     Revoke46(f);Save();
   }
   if(ImGui.IsItemHovered())ImGui.SetTooltip("默认开启。此好友每次指挥都需你允许，组合只确认一次。关闭后可直接执行已授权项目。发言控制不受影响。");
   Fit("共享游戏 ID");
   bool identity=ShareGameId(f);
   if(ImGui.Checkbox("共享游戏 ID",ref identity)){
     if(identity)cfg.HiddenGameId44.Remove(ModScope(f));else cfg.HiddenGameId44.Add(ModScope(f));
     dirty=true;Save();
     if(!identity&&cfg.SameMap){ResetSession();return;}
   }
   if(ImGui.IsItemHovered())ImGui.SetTooltip("仅向此好友共享角色名和原始服务器，不附坐标。关闭后无法核验同地图；不删除已保存备注。");
   Fit("显示 Mod 名");
   bool show=ShowModName(f);
   if(ImGui.Checkbox("显示 Mod 名",ref show)){
     cfg.ModNameLinks??=new();
     if(show)cfg.ModNameLinks.Add(ModScope(f));else cfg.ModNameLinks.Remove(ModScope(f));
     dirty=true;Save();
   }
   if(ImGui.IsItemHovered())ImGui.SetTooltip("默认关闭。向此好友显示已开放替换动作的 Mod 名称，不分享路径、选项或本地备注。");
 }
}
