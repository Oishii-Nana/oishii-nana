$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$dir=[IO.Directory]::CreateTempSubdirectory('Resonance-Profile-').FullName
function MapOf([long]$a,[long]$b){
 $m=[System.Collections.Generic.Dictionary[int,long]]::new()
 if($a){$m.Add(1,$a)}
 if($b){$m.Add(2,$b)}
 return $m
}
$m=MapOf 200 500
$test=[Resonance.Shared.PairProfile]::new($dir,2,$m)
$main=[Resonance.Shared.PairProfile]::new($dir,1,$m)
try{
 if($main.Test -or !$test.Test -or $main.Folder -eq $test.Folder){throw 'mixup'}
 $blocked=$false
 try{$other=[Resonance.Shared.PairProfile]::new($dir,2,$m)}catch{$blocked=$true}
 if(!$blocked){throw 'second writer'}
 $row=$test.Read[System.Collections.Generic.Dictionary[string,string]]()
 if($row.Count){throw 'inheritance'}
 foreach($i in 1..3){$row['name']="test$i";$test.Write[System.Collections.Generic.Dictionary[string,string]]($row)}
 if((Test-Path "$dir/Settings.json") -or (gc "$dir/SecondClient/Settings.json.bak"|ConvertFrom-Json).name -ne 'test2'){throw 'isolation or backup'}
}finally{$main.Dispose();$test.Dispose()}
$test=[Resonance.Shared.PairProfile]::new($dir,2,(MapOf 0 500))
try{if($test.Read[System.Collections.Generic.Dictionary[string,string]]()['name'] -ne 'test3'){throw 'reload'}}finally{$test.Dispose()}
'PASS: independent profile, stale PID, exclusive writes, backup, reload'

function Verify($id,$map,$expected){
 $p=[Resonance.Shared.PairProfile]::new($dir,$id,$map)
 try{if($p.Test -ne $expected){throw "slot mismatch $id"}}finally{$p.Dispose()}
}
Verify 2 (MapOf 0 500) $true
Verify 1 (MapOf 700 500) $false
Verify 2 (MapOf 900 800) $false
Verify 1 (MapOf 900 800) $true
Verify 1 (MapOf 1100 0) $false
Verify 2 (MapOf 1100 1200) $true
$m=MapOf 1100 1200
$m.Add(3,1300)
$blocked=$false
try{$extra=[Resonance.Shared.PairProfile]::new($dir,3,$m)}catch{$blocked=$true}
if(!$blocked){throw 'third writer'}
'PASS: reversed load, survivor reload, replacement, PID reuse, restart and third-window guard'