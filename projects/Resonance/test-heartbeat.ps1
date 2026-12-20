$ErrorActionPreference='Stop'
$s=gc "$PSScriptRoot/Resonance.Client/Pair.cs" -Raw
$i=$s.IndexOf(' record Click(')
$methods=$s.Substring($i,$s.IndexOf(' void Send(string op=')-$i)
Add-Type -TypeDefinition @"
using System;
using System.Linq;
public class ButtonTest{
 record Friend(string uid,string link,string pending=null);
 record State(string uid,Friend[] friends,string[] incoming,string[] blocked);
 State state=new("me",new[]{new Friend("p","first")},new string[0],new string[0]);
 bool Interactive=true,leaving=false,discard=false;
 object call;string result;int sent;
 void Send(string op,string peer,string id,string tag){sent++;}
 $methods
 public void Test(){
   for(int i=0;i<120;i++){
     syncing=true;call=new object();if(UserBusy)throw new Exception("sync");
     call=null;syncing=false;if(UserBusy)throw new Exception("idle");
   }
   call=new object();if(!UserBusy)throw new Exception("operation");
   syncing=true;Submit("remove","p");Submit("block","p");
   if(!UserBusy||sent!=0||pendingClick.Op!="remove")throw new Exception("serialize");
   call=null;FlushClick();FlushClick();if(sent!=1)throw new Exception("once");
   call=new object();Submit("block","p");state.friends[0]=new Friend("p","second");call=null;FlushClick();
   call=new object();Submit("remove","p");discard=true;call=null;FlushClick();
   if(sent!=1||string.IsNullOrEmpty(result))throw new Exception("stale");
 }
}
"@
[ButtonTest]::new().Test()
'PASS 120 heartbeat transitions, busy, delayed click once, link change and discard'
