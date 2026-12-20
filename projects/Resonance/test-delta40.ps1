$ErrorActionPreference='Stop'
$s=gc "$PSScriptRoot/Resonance.Client/Pair.cs" -Raw
function Part($a,$b){$i=$s.IndexOf($a);$s.Substring($i,$s.IndexOf($b,$i)-$i)}
$impl0=Part ' record Card(' ' State state;'
$impl1=Part ' int quiet40;' ' record Change38('
$impl2=Part ' static State Merge40(' ' void NetworkTick('
Add-Type -TypeDefinition @"
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
public class DeltaCheck40{
 record Presence(string name,int home,int map);
 $impl0
 State state;
 bool open=false,dirty=false;
 long active38=0;
 object pendingClick=null;
 $impl1
 $impl2
 public void Run(){
   var cards=new[]{new Card("12","test","abc")};
   var a=new Peer("A","a",true,cards);
   var b=new Peer("B","b",true,cards);
   state=new State("me",new string[0],new[]{a,b},new string[0],new Ask[0]);
   State diff=state with {base40="r",order40=new[]{"b","a"},friends=new[]{a with {busy=true,cards=null}}};
   var d=Merge40(state,"r",diff);
   if(d.friends[0]!=b||d.friends[1].busy!=true||d.friends[1].cards!=cards)throw new Exception("reuse");
   d=Merge40(state,"r",diff with {order40=new[]{"a"},friends=new[]{a with {cards=Array.Empty<Card>()}}});
   if(d.friends.Length!=1||d.friends[0].cards.Length!=0)throw new Exception("revoke");
   foreach(var fault in new[]{diff with {base40="x"},diff with {uid="other"},diff with {order40=new[]{"a","a"}},diff with {order40=new[]{"c"}},diff with {friends=new[]{a with {cards=null,online=false}}}}){
    try{Merge40(state,"r",fault);}catch(InvalidOperationException){continue;}
    throw new Exception("invalid delta accepted");
   }
   quiet40=5;if(Interval40()!=2)throw new Exception("online");
   state=state with {friends=Array.Empty<Peer>()};
   if(Interval40()!=5)throw new Exception("quiet");
   open=true;if(Interval40()!=1)throw new Exception("open");
   open=false;dirty=true;if(Interval40()!=1)throw new Exception("dirty");
 }
}
"@
[DeltaCheck40]::new().Run()
'PASS client delta reuse, reorder, revoke, missing baseline, offline and heartbeat'
