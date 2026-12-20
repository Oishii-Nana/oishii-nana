$ErrorActionPreference='Stop'
$s=gc "$PSScriptRoot/Resonance.Client/Pair.cs" -Raw
$i=$s.IndexOf(' string ModScope(')
$impl=$s.Substring($i,$s.IndexOf(' static Card Project(')-$i)
$p=gc "$PSScriptRoot/Resonance.Client/Plugin.cs" -Raw
$init=($p -split 'InitSharing\(\);listen=')[1].Split(';')[0]
Add-Type -TypeDefinition @"
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
public class Check44{
 record Peer(string link,string uid);
 public class Config{
  public string Endpoint="one";
  public bool Paused,ListenOffline41,ListenByDefault=true;
  public bool? LocalListen41;
  public HashSet<string> ModNameLinks=new(),HiddenGameId44=new();
  public Dictionary<string,string> AutoIds44=new(),FriendNotes=new();
 }
 Config cfg=new();
 Config Account=>cfg;
 $impl
 bool Reload(){
   var opts=new JsonSerializerOptions{IncludeFields=true};
   cfg=JsonSerializer.Deserialize<Config>(JsonSerializer.Serialize(cfg,opts),opts);
   return $init;
 }
 public void Run(){
  var a=new Peer("A","1");var b=new Peer("B","2");
  if(ShowModName(a)||!ShareGameId(a)||FriendTitle(a)!="1")throw new Exception("default");
  cfg.ModNameLinks.Add(ModScope(a));cfg.HiddenGameId44.Add(ModScope(a));
  cfg.AutoIds44[ModScope(a)]="Player@Home";
  if(!Reload()||!ShowModName(a)||ShowModName(b)||ShareGameId(a)||!ShareGameId(b)||FriendTitle(a)!="Player@Home")throw new Exception("isolation");
  cfg.FriendNotes[a.link]="manual";if(FriendTitle(a)!="manual")throw new Exception("overwrite");
  cfg.Endpoint="two";if(ShowModName(a)||AutoId(a)!="")throw new Exception("scope");
  if(ActionLabel("挥手","Example")!="Example · 挥手"||ActionLabel("挥手",@"C:\mods")!="挥手"||ActionLabel("挥手",new string('a',400)).Length>224)throw new Exception("label");
  cfg.LocalListen41=false;if(Reload())throw new Exception("off");
  cfg.LocalListen41=true;if(!Reload())throw new Exception("on");
  cfg.Paused=true;if(Reload())throw new Exception("emergency");
  cfg.ListenOffline41=true;if(!Reload())throw new Exception("offline");
  cfg.Paused=false;cfg.LocalListen41=null;cfg.ListenByDefault=false;if(Reload())throw new Exception("legacy");
 }
}
"@
[Check44]::new().Run()
'PASS 44 privacy, per-friend names, notes, saved on/off and paused reload'
