$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
foreach($s in '', '-1', '5.0', '2147483648','a','1,2'){if($null -ne [Resonance.Shared.Online45]::Parse($s)){throw $s}}
foreach($s in '0','1','10002'){if([Resonance.Shared.Online45]::Parse($s) -ne [int]$s){throw $s}}
'PASS online count parser'
