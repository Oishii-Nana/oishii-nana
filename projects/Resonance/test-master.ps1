$ErrorActionPreference='Stop'
function Part($name,$a,$b){
 $s=Get-Content "$PSScriptRoot/Resonance.Client/$name.cs" -Raw
 $i=$s.IndexOf($a);$j=$s.IndexOf($b,$i+1)
 if($i -lt 0 -or $j -lt 0){throw $name}
 $s.Substring($i,$j-$i)
}
# Compile actual client transitions against isolated I/O, no game or network.
Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
public class MasterTest {
 class C {public bool Paused=true,Offline=true,ListenByDefault=true,ListenOffline41=false;public bool? LocalListen41=true;public bool? AutoSync;public int ConfirmMask=0;public HashSet<string> Manual=new();}
 C cfg=new();
 bool open=true;
$(Part Controls ' bool Live=>' "`n")
bool loaded=true,conflict=false,listen,dirty,supportsMap,supports31=false,discard;
 int failures=0,saves;
 string netStatus,result,remoteNote,tellStatus,revision;
 object tell,queued,state,call;
 class Run {public string Link=null,Sender=null;}
 Run running;
 DateTime poll;long sourceDue;
 Dictionary<string,string> refs=new();
 void EndRoutine(string reason)=>running=null;
 void Log(string msg){}
 void Save()=>saves++;
$(Part Controls ' bool LegacyHold' ' static readonly string[] kinds')
$(Part SessionGuard ' void CancelPeer' ' ulong observed')
$(Part ChannelControl ' void ListenOff' ' void ChannelControls')
bool ScopeConfirmed()=>true;
$(Part Shortcuts ' bool localServer' "`n")
 public void Test(){
   StartService();
   if(!Interactive||cfg.Offline||cfg.AutoSync!=true||!listen||saves!=1)throw new Exception("start");
   open=false;if(!localServer||!Interactive)throw new Exception("background");
   open=true;listen=true;running=new();state=tell=queued=call=new object();refs["a"]="b";
   Halt();
   open=false;if(Live||localServer||Interactive||listen||!cfg.Offline||cfg.AutoSync!=false||running!=null||tell!=null||state!=null||queued!=null||refs.Count!=0||!discard||saves!=2)throw new Exception("stop");
   conflict=true;StartService();if(localServer)throw new Exception("binding");
   conflict=false;cfg.Manual.Add("a");StartService();if(localServer)throw new Exception("legacy");
   cfg.Manual.Clear();StartService();if(!Interactive||!listen||saves!=3)throw new Exception("restart");
   cfg.LocalListen41=false;Halt();StartService();if(listen)throw new Exception("explicit off");
   cfg.LocalListen41=null;cfg.ListenByDefault=false;StartService();if(listen)throw new Exception("legacy off");
   cfg.ListenByDefault=true;StartService();CancelSpeech();if(!listen)throw new Exception("temporary pause");
 }
}
"@ -IgnoreWarnings -WarningAction SilentlyContinue
[MasterTest]::new().Test()
$code=(gc "$PSScriptRoot/Resonance.Client/*.cs") -join "`n"
foreach($gone in '连接配对服务','暂停所有互动','手动确认','单件试穿','恢复互动前状态','已读取 ','本地试算','ConfirmationBar','NeedsConfirm','coldSync'){
 if($code.Contains($gone)){throw $gone}
}
'PASS: master on/off, default listener state, queue and references cleared, pending result discarded flag, restart, background, binding and legacy holds; layout source checks'
