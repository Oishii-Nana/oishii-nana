$ErrorActionPreference='Stop'
function Part($file,$start,$end){
 $s=Get-Content "$PSScriptRoot/Resonance.Client/$file.cs" -Raw
 $i=$s.IndexOf($start)
 $s.Substring($i,$s.IndexOf($end,$i)-$i)
}
$direct=Part AccessControls ' bool DirectIds(' ' void DirectBox('
$speech=Part Controls ' bool EmoteAllowed(' ' bool AllowedTell('
$peer=Part Dependencies32 ' bool PeerCommand(' ' bool PeerDependency('
Add-Type -TypeDefinition @"
using System;
using System.Linq;
using System.Collections.Generic;
public class DirectTest{
 record ActionRow(uint Id,string Cmd);
 record Peer();
 class Settings{public HashSet<uint> DisabledActions=new();}
 Settings cfg=new();
 bool IndexChanged=false;
 object scan=null,cache=new();
 string issue="";
 int errors=0;
 List<int> pending=new();
 Dictionary<int,uint> items=new();
 Dictionary<uint,int> active=new(){{1,1}};
 bool Ready()=>true;
 bool ActionReady()=>true;
 int mask=3;
 bool PermitKind(int i)=>(mask&(1<<i))!=0;
 bool PeerCategoryAllowed(Peer peer,string kind)=>true;
 ushort[] PlayIds(string cmd)=>cmd switch{"mod"=>new ushort[]{1},"base"=>new ushort[]{2},"dup"=>new ushort[]{1,3},_=>Array.Empty<ushort>()};
 $direct
 $speech
 $peer
 public void Run(){
   var p=new Peer();var a=new ActionRow(1,"mod");
   if(!CanDirect(a)||!PeerCommand(p,"mod")||CanDirect(new(4,"")))throw new Exception("default");
   cfg.DisabledActions.Add(1);
   if(CanDirect(a)||CanDirect(new(3,"dup"))||PeerCommand(p,"mod")||PeerCommand(p,"dup"))throw new Exception("revoked");
   if(!EmoteAllowed("mod")||!EmoteAllowed("base"))throw new Exception("speech incorrectly blocked");
   mask=1;
   if(EmoteAllowed("mod")||!EmoteAllowed("base"))throw new Exception("scope");
   cfg.DisabledActions.Remove(1);
   if(!CanDirect(a)||!PeerCommand(p,"mod"))throw new Exception("restore");
 }
}
"@
[DirectTest]::new().Run()
$pair=gc "$PSScriptRoot/Resonance.Client/Pair.cs" -Raw
$exec=gc "$PSScriptRoot/Resonance.Client/PeerExecution.cs" -Raw
if(!$pair.Contains('active.ContainsKey(r.Id)&&CanDirect(r)') -or !$exec.Contains('CanDirect(row)&&PlayGameEmote')){throw 'missing enforcement'}
if(Select-String "$PSScriptRoot/Resonance.Client/*.cs" -Pattern 'ShortNames|cfg.Nickname|nick=|匹配简写|个人昵称|开启后向配对服务'){throw 'removed feature'}
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$a=[Resonance.Shared.Access]::new()
if($a.Designs.Count -or $a.Bodies.Count){throw 'defaults'}
'PASS friend controls independent from speech and preset defaults'
