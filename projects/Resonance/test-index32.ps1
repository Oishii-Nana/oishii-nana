param([int]$count=128,[string]$dll="$PSScriptRoot/../Preview/Resonance.dll")
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path $dll))
$dir=[IO.Directory]::CreateTempSubdirectory('ResIndex32-').FullName
$names=[string[]](1..$count|%{"fixture-$_"})
foreach($n in $names){
 [void][IO.Directory]::CreateDirectory("$dir/$n")
 [IO.File]::WriteAllText("$dir/$n/default_mod.json",'{"Files":{"chara/action/emote/'+$n+'.tmb":"a"}}')
}
$index=[Resonance.Shared.Scan+Index]::new()
function RunScan([string]$label,[string[]]$dirs){
 $ids=[Collections.Generic.Dictionary[string,string]]::new()
 $sw=[Diagnostics.Stopwatch]::StartNew()
 $r=[Resonance.Shared.Scan]::ReadCached($dir,$dirs,[Threading.CancellationToken]::None,$ids,$index)
 $sw.Stop()
 if($r.Item1.Count -ne $dirs.Count -or $r.Item2 -ne 0){throw 'incomplete'}
 "$label files=$($dirs.Count) ms=$([math]::Round($sw.Elapsed.TotalMilliseconds,2))"
 if($label -eq 'change' -and (!$r.Item1.Contains('chara/action/emote/new.tmb') -or $r.Item1.Contains('chara/action/emote/fixture-1.tmb'))){throw 'stale'}
}
RunScan cold $names
RunScan warm $names
[IO.File]::WriteAllText("$dir/fixture-1/default_mod.json",'{"Files":{"chara/action/emote/new.tmb":"replacement"}}')
RunScan change $names
$file=Join-Path $dir 'fixture-1\default_mod.json'
$stamp=[IO.File]::GetLastWriteTimeUtc($file)
[IO.File]::WriteAllText($file,'{"Files":{"chara/action/emote/old.tmb":"replacement"}}')
[IO.File]::SetLastWriteTimeUtc($file,$stamp)
$withoutInvalidation=[Resonance.Shared.Scan]::ReadCached($dir,$names,[Threading.CancellationToken]::None,[Collections.Generic.Dictionary[string,string]]::new(),$index)
if(!$withoutInvalidation.Item1.Contains('chara/action/emote/new.tmb')){throw 'fixture did not preserve stale metadata case'}
$index.Invalidate($file)
$sameMetadata=[Resonance.Shared.Scan]::ReadCached($dir,$names,[Threading.CancellationToken]::None,[Collections.Generic.Dictionary[string,string]]::new(),$index)
if(!$sameMetadata.Item1.Contains('chara/action/emote/old.tmb') -or $sameMetadata.Item1.Contains('chara/action/emote/new.tmb')){throw 'same-metadata invalidation failed'}
RunScan reduced $names[1..($count-1)]
if($index.PSObject.Properties['Count'] -and $index.Count -ne $count-1){throw 'cache retention'}
'PASS: cold, warm, replacement and removal from directory list'
