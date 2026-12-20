$ErrorActionPreference="Stop"
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$r=[Resonance.Shared.Shortcut]::Example()
$r.Category="历史分类"
$v=[Resonance.Shared.Shortcut]::CategoryOptions([Resonance.Shared.Shortcut[]]@($r,$r),"旧草稿")
if($v[0] -ne "" -or $v -notcontains "旧草稿" -or $v -notcontains "动作" -or @($v|Where-Object {$_ -eq "历史分类"}).Count -ne 1){throw "categories"}
if($r.Category -ne "历史分类"){throw "mutated"}
"PASS: category defaults, saved names, drafts and deduplication"
