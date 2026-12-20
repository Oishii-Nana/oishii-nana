$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
foreach($text in 'gla 夏日 礼服；c+ 日常','GLA　夏日 礼服;C+　日常','预设 夏日 礼服;体型 日常'){
 $s=[Resonance.Shared.Routine]::Parse($text)
 if(($s.Kind -join ',') -ne 'Design,Body' -or $s[0].Value -ne '夏日 礼服' -or $s[1].Value -ne '日常'){throw $text}
}
$r=[Resonance.Shared.Shortcut]::Example()
foreach($old in '外观','体型'){
 $r.Category=$old
 $label=if($old -eq '外观'){'gla'}else{'c+'}
 $opts=[Resonance.Shared.Shortcut]::CategoryOptions([Resonance.Shared.Shortcut[]]@($r),$old)
 if($opts -contains $old -or @($opts|? {$_ -eq $label}).Count -ne 1 -or !$r.PublicLabel().Contains($label) -or $r.Category -ne $old){throw $old}
}
$key=''
if([Resonance.Shared.DesignKeys]::Parse('glamor',[ref]$key) -or [Resonance.Shared.DesignKeys]::ParseBody('c++ xyz',[ref]$key)){throw 'prefix'}
'PASS 42 labels, legacy and new step parsing, category deduplication'
