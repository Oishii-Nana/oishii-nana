$ErrorActionPreference='Stop'
function Part($name,$a,$b){
 $s=gc "$PSScriptRoot/Resonance.Client/$name.cs" -Raw
 $i=$s.IndexOf($a);$j=$s.IndexOf($b,$i+1)
 if($i -lt 0 -or $j -lt 0){throw $name}
 $s.Substring($i,$j-$i)
}
$policy=(gc "$PSScriptRoot/Resonance.Shared/PeerCategoryPolicy.cs" -Raw).Split('namespace Resonance.Shared;')[-1]
$part1=Part Pair ' record Card(' ' State state;'
$part2=Part Pair ' string ModScope(' ' bool ShareGameId'
$part3=Part Approval46 ' bool NeedsApproval46' ' string RequestName46'
$part4=Part Panel ' void Revoke46' ' void PeerCategoryControls'
$part5=Part PeerExecution ' void ProcessPeerRequest' ' bool ExecutePeer'
Add-Type -TypeDefinition @"
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
$policy
public class ApprovalTest {
 record Presence(string name,int home,int map);
 $part1
 $part2
 $part3
 $part4
 $part5
 class Settings { public string Endpoint="one";public bool Paused=false;public HashSet<string> DirectLinks46=new(),Muted=new(); }
 Settings cfg=new();
 Settings Account=>cfg;
 State state;
 bool Live=true,localServer=true,Blocked=false,dirty=false;
 object call=null,running=null,queued=null;
 class Objects {public object LocalPlayer=new();}
 Objects objects=new();
 class Slot {public string Key()=>"action";}
 Dictionary<uint,Slot> active=new(){{3,new Slot()}};
 Dictionary<string,string> refs=new();
 Dictionary<string,long> consumed=new();
 long receivedBase,noteUntil;
 string remoteNote,revision="rev",outcome="";
 DateTime poll;
 int plays,sync;
 bool PeerOK(Peer f)=>true;
 bool PeerCategoryAllowed(Peer f,string kind)=>true;
 string RequestName46(Ask q)=>q.id;
 string FriendTitle(Peer f)=>f.uid;
 void Send(string op="sync",string peer="",string id="",string outcome=""){if(op=="sync")sync++;this.outcome=outcome;}
 void Log(string text){}
 bool ExecutePeer(Peer f,Ask q,out string label){plays++;label=q.id;return true;}
 void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 public void Test(){
   var a=new Peer("A","alpha",true,Array.Empty<Card>());
   var b=new Peer("B","beta",true,Array.Empty<Card>());
   Check(NeedsApproval46(a)&&NeedsApproval46(b),"initial");
   cfg.DirectLinks46.Add(ModScope(b));
   var opt=new JsonSerializerOptions{IncludeFields=true};
   cfg=JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(cfg,opt),opt);
   Check(NeedsApproval46(a)&&!NeedsApproval46(b)&&NeedsApproval46(b with{link="new"}),"scope");
   cfg.Endpoint="two";Check(NeedsApproval46(b),"endpoint");cfg.Endpoint="one";
   int n=0;
   foreach(var id in new[]{"3","d","b","s","c"}){
     var q=new Ask("A",id,"tag","t"+n,30000,id=="d");
     receivedBase=Environment.TickCount64;
     state=new State("me",Array.Empty<string>(),new[]{a,b},Array.Empty<string>(),new[]{q});
     refs["alpha:"+(id=="3"?"action":id)]="tag";
     ProcessPeerRequest();ProcessPeerRequest();Check(plays==n&&approval46!=null,"wait");
     approval46.Answer=true;ProcessPeerRequest();Check(plays==n&&approval46.Sent,"refresh");
     state=state with{requests=new[]{q with{ms=28000}}};ProcessPeerRequest();
     Check(plays==++n&&approval46==null&&outcome=="started","allow");ProcessPeerRequest();Check(plays==n,"repeat");
   }
   var msg=new Ask("A","3","tag","decline",30000);
   state=state with{requests=new[]{msg}};ProcessPeerRequest();approval46.Answer=false;ProcessPeerRequest();
   Check(plays==n&&outcome=="declined","deny");
   msg=msg with{ticket="expire"};state=state with{requests=new[]{msg}};ProcessPeerRequest();approval46.Answer=true;
   receivedBase-=31000;ProcessPeerRequest();Check(plays==n&&approval46==null&&revision=="","expired");
   receivedBase=Environment.TickCount64;refs["beta:action"]="tag";
   msg=msg with{ticket="pending"};state=state with{requests=new[]{msg}};ProcessPeerRequest();
   state=state with{requests=new[]{msg,msg with{from="B",ticket="direct"}}};ProcessPeerRequest();
   Check(plays==++n&&approval46!=null,"other friend");
   state=state with{requests=new[]{msg}};approval46.Answer=true;ProcessPeerRequest();
   Revoke46(a);cfg.DirectLinks46.Add(ModScope(a));ProcessPeerRequest();
   Check(plays==n&&approval46==null&&refs.ContainsKey("beta:action"),"revocation");
 }
}
"@ -IgnoreWarnings -WarningAction SilentlyContinue
[ApprovalTest]::new().Test()
'PASS: opt-out scope, reload, five types, one-time approval, denial, expiry, direct friend, stale authorization'
