$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$denied=[Collections.Generic.HashSet[string]]::new()
$expected=[Collections.Generic.Dictionary[string,string]]::new()
$expected['123']='动作';$expected['d'+('0'*32)]='gla';$expected['b'+('0'*32)]='c+';$expected['s'+('0'*32)]='转义';$expected['c'+('0'*32)]='组合'
foreach($id in $expected.Keys){
 $category=[Resonance.Shared.PanelPolicy]::Category($id,'unused')
 if($category -ne $expected[$id]){throw "category $id => $category"}
 if(![Resonance.Shared.PeerCategoryPolicy]::Allows($denied,$category)){throw "default denied $category"}
 [void]$denied.Add($category)
 if([Resonance.Shared.PeerCategoryPolicy]::Allows($denied,$category)){throw "revocation $category"}
 [void]$denied.Remove($category)
}
$ui=Get-Content "$PSScriptRoot/Resonance.Client/Panel.cs" -Raw
if($ui.Contains('双方权限总览') -or $ui.Contains('ShareControls')){throw 'obsolete overview/grant UI'}
'PASS: category mapping, default allow, category revocation, removed overview and per-item grants'
