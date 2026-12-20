$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$root=[IO.Directory]::CreateTempSubdirectory("Res38-").FullName
[void][IO.Directory]::CreateDirectory("$root/fixture")
$file="$root/fixture/default_mod.json"
[IO.File]::WriteAllText($file,'{"Files":{"chara/action/emote/a.pap":"x"}}')
function Run($ix){
 $ids=[Collections.Generic.Dictionary[string,string]]::new()
 [Resonance.Shared.Scan]::SharedRead($root,@('fixture'),[Threading.CancellationToken]::None,$ids,$ix,$root)
}
$a=[Resonance.Shared.Scan+Index]::new();$b=[Resonance.Shared.Scan+Index]::new()
$first=Run $a;$second=Run $b
if($b.SharedHits -ne 1 -or !$first.Item1.SetEquals($second.Item1)){throw 'read-only reuse'}
[IO.File]::WriteAllText($file,'{"Files":{"chara/action/emote/b.pap":"x"}}')
$next=Run ([Resonance.Shared.Scan+Index]::new())
if(!$next.Item1.Contains('chara/action/emote/b.pap') -or $next.Item1.Contains('chara/action/emote/a.pap')){throw 'replacement'}
'PASS two independent cache readers and same-size replacement'
