$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
foreach($mask in 0..63){
 foreach($k in 0..5){
 if([Resonance.Shared.Interaction]::Permit($mask,$k) -ne [bool]($mask -band (1 -shl $k))){throw "matrix $mask $k"}
 }
}
foreach($i in 0..3){
 foreach($j in 0..3){
 $items=[Collections.Generic.List[string]]::new()
 $items.AddRange([string[]]@('挥手','等待 2','体型 日常','预设 测试'))
 $expected=$items[$i];$items.RemoveAt($i);$items.Insert($j,$expected)
 if([Resonance.Shared.Interaction]::Move("挥手;等待 2；体型 日常；预设 测试",$i,$j) -ne ($items -join "；")){throw 'order'}
 }
}
$dst=[Collections.Generic.HashSet[string]]::new()
$dst.UnionWith([string[]]@('pin','r:old','v:old'))
[Resonance.Shared.Interaction]::Replace($dst,[string[]]@('v:new','r:new','catalog:allowed','other'))
if(!$dst.SetEquals([string[]]@('pin','v:new','r:new','catalog:allowed'))){throw 'template'}
[Resonance.Shared.Interaction]::Replace($dst,[string[]]@())
if(!$dst.SetEquals([string[]]@('pin'))){throw 'revoke'}
"PASS: 384 permission flags, 16 reorder cases, copy and revoke"
