$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$t=[Resonance.Shared.Guard32]
$g=[Collections.Generic.HashSet[string]]::new()
foreach($k in 'd','b'){
 $id=$k+('1'*32)
 foreach($i in 0..7){
  $ok=$t::Permit(($i -band 1) -ne 0,($i -band 2) -ne 0,($i -band 4) -ne 0,$g,$id)
  if($ok -ne ($i -eq 7)){throw "preset $i"}
 }
 [void]$g.Add("r:$id");$t::Batch($g,[string[]]@('r:s1','v:s1'),$true)
 if(!$g.Contains("r:$id") -or !$t::Direct($g,'s1')){throw 'batch'}
 $g.Clear()
}
foreach($m in 0,5,6){
 if(!$t::Map($false,5,$m) -or $t::Map($true,5,$m) -ne ($m -eq 5)){throw 'map'}
}
[void]$g.Add('A@W')
if($t::Identity('A@W',$g) -or !$t::Identity('A@X',$g) -or $t::Identity('',$g)){throw 'identity'}
foreach($i in 0..7){
 $a=($i -band 1) -ne 0;$b=($i -band 2) -ne 0;$c=($i -band 4) -ne 0
 if($t::CanConnect($a,$b,$c) -ne ($i -eq 5)){throw 'connect'}
 foreach($auto in $true,$false,$null){
   if($t::Started($a,$b,$auto,$c) -ne ($i -eq 0 -and $auto -ne $false)){throw 'startup'}
 }
}
if($t::Backoff(1,0) -ne 2 -or $t::Backoff(30,.5) -ne 30.5){throw 'retry'}
'PASS: both preset truth tables, batch isolation, deny, map, master startup and legacy hold, connection gates and backoff'
