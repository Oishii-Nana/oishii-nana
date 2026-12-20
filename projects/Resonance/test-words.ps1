$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$t=[Resonance.Shared.EmoteLookup]
if(($t::Words("  A　a   星  ") -join ',') -ne 'A,星'){throw 'words'}
if($t::Words('a b c d e f g h i').Count){throw 'limit'}
if($t::Read("星",@("Hey"),"  hEy　 @aB ") -cne "@aB"){throw 'alias'}
if($t::Read("星",@("Hey"),"HEY  预设　 A   b") -cne "预设 A b"){throw 'clean'}
if($t::Read("星",@("Hey"),"Heyx A") -or $t::Read("星",@("Hey"),"Hey A`nB")){throw 'boundary'}
'PASS keywords normalization and boundaries'
