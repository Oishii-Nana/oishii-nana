$ErrorActionPreference='Stop'
[Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))|Out-Null
$root=Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$dir=New-Item -ItemType Directory -Path "$root/fixture"
'{"Files":{"chara/action/emote/wave.tmb":"a","chara/item/foo.tex":"b"}}'|Set-Content "$dir/default_mod.json"
'{"Options":[{"FileSwaps":{"chara/human/c0101/animation/a0001/emote/wave.pap":"x"}}]}'|Set-Content "$dir/group_001.json"
'{'|Set-Content "$dir/group_002.json"
$r=[Resonance.Shared.Scan]::Read($root,@("fixture"),[Threading.CancellationToken]::None)
$wins=[Collections.Generic.Dictionary[uint32,Resonance.Shared.Scan+Winner]]::new()
foreach($p in -5,80,1,80){[Resonance.Shared.Scan]::Pick($wins,1,[Resonance.Shared.Scan+Winner]::new("M$p","N$p",$p))}
[Resonance.Shared.Scan]::Pick($wins,2,$null)
if($wins.Count -ne 1 -or $wins[1].Priority -ne 80){throw 'Priority selection'}
'{"Groups":[{"Options":[{"Files":{"chara/human/c0701/animation/a0001/bt_common/emote/loop_emot23_loop.pap":"test"}}]}]}'|Set-Content "$dir/meta.json"
$modern=[Resonance.Shared.Scan]::Read($root,@("fixture"),[Threading.CancellationToken]::None)
if($modern.Item1.Count -ne 3 -or 'emote/loop_emot23_loop' -notin @($modern.Item1|%{[Resonance.Shared.Scan]::Stem($_)})){throw 'Modern metadata'}
[IO.File]::Delete("$dir/meta.json")
'PASS: priority, hidden unmodified, modern meta.json'
if($r.Item2 -ne 1 -or $r.Item1.Count -ne 2){throw "Unexpected scan counts"}
$keys=$r.Item1|%{[Resonance.Shared.Scan]::Key($_)}
if('emote/wave.pap' -notin $keys -or 'emote/wave.tmb' -notin $keys){throw "Unexpected keys"}
'PASS: PAP, TMB, ignored texture, malformed JSON'
foreach($name in 'default_mod.json','group_001.json','group_002.json'){[IO.File]::Delete("$dir/$name")}
[IO.Directory]::Delete($dir.FullName)
[IO.Directory]::Delete($root)