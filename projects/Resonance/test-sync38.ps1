$ErrorActionPreference='Stop'
$s=gc "$PSScriptRoot/Resonance.Client/Pair.cs" -Raw
$i=$s.IndexOf(' int Interval38()')
$impl=$s.Substring($i,$s.IndexOf(' record Click(')-$i)
Add-Type -TypeDefinition @"
using System;
using System.Linq;
using System.Collections.Generic;
public class Check38{
 record Card(string id,string name,string @ref);
 record Friend(bool online);
 record State(Friend[] friends);
 bool open,dirty;
 long active38;
 object pendingClick;
 State state;
 $impl
 public void Run(){
   open=false;dirty=false;active38=0;pendingClick=null;
   state=new(new[]{new Friend(false)});
   if(Interval38()!=3)throw new Exception("idle");
   state=new(new[]{new Friend(true)});
   if(Interval38()!=2)throw new Exception("online");
   open=true;if(Interval38()!=1)throw new Exception("open");
   open=false;active38=Environment.TickCount64+5000;if(Interval38()!=1)throw new Exception("click");
   var a=new Card("1","a","x");var b=new Card("2","b","y");
   var before=new Dictionary<string,List<Card>>{{"friend",new(){a,b}},{"paused",new(){a}}};
   if(Changes38(before,before).Count!=0)throw new Exception("unchanged");
   var c=b with {@ref="z"};
   var after=new Dictionary<string,List<Card>>{{"friend",new(){c}},{"new",new(){a}}};
   var diff=Changes38(before,after);
   if(diff.Count!=3||diff["friend"].put.Single()!=c||diff["friend"].remove.Single()!="1"||diff["paused"].remove.Single()!="1"||diff["new"].put.Single()!=a)throw new Exception("patch");
 }
}
"@
[Check38]::new().Run()
'PASS sync38'
