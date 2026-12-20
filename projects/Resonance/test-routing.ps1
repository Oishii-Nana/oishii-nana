$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$d=[IO.Directory]::CreateTempSubdirectory('Route32-').FullName
$root="$d/Resonance"
$main="$d/Resonance.json"
[void][IO.Directory]::CreateDirectory("$root/SecondClient")
'{"BoundCharacter":"A@Home"}'|Set-Content $main
'{"BoundCharacter":"B@Home"}'|Set-Content "$root/SecondClient/Settings.json"
$m=[Collections.Generic.Dictionary[int,long]]::new();$m.Add(1,100);$m.Add(2,200);$m.Add(3,300)
function OpenSlot($id,$name){[Resonance.Shared.PairProfile]::new($root,$id,$m,$name,$main)}
function Reject($id,$name){$failed=$false;try{$x=OpenSlot $id $name;$x.Dispose()}catch{$failed=$true};if(!$failed){throw "Unexpected route $id"}}
$b=OpenSlot 1 'B@Home'
try{
 if(!$b.Test){throw 'reverse B'}
 Reject 2 'B@Home'
 $a=OpenSlot 2 'A@Home'
 try{if($a.Test){throw 'reverse A'};Reject 3 'A@Home'}finally{$a.Dispose()}
 Reject 2 'A@Other'
}finally{$b.Dispose()}
$a=OpenSlot 1 'A@Home';if($a.Test){throw 'switch'};$a.Dispose()
$b=OpenSlot 2 'B@Home';if(!$b.Test){throw 'switch2'};$b.Dispose()
'{"BoundCharacter":"A@Home"}'|Set-Content "$root/SecondClient/Settings.json"
Reject 1 'A@Home'
'PASS: reverse binding, occupied lease, other world, switch and duplicate conflict'
