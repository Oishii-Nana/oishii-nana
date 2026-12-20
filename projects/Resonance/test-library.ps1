$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$options=[Collections.Generic.Dictionary[string,Collections.Generic.List[string]]]::new()
$options.Add('姿态',[Collections.Generic.List[string]]@('乙','甲'))
$a=[Resonance.Shared.Archive]::Variant($options)
$options['姿态'].Reverse()
$b=[Resonance.Shared.Archive]::Variant($options)
if($a.Item1 -ne $b.Item1){throw 'unstable key'}
$options['姿态'].RemoveAt(0)
$c=[Resonance.Shared.Archive]::Variant($options)
$m=[Resonance.Shared.Memo]::new()
$m.Action=203;$m.Mod='source-a';$m.Source='模型 A';$m.Variant=$a.Item1;$m.Options=$a.Item2
$m=$m.WithText('靠墙','背靠效果')
$k=$m.Key()
$m.Source='改名后'
if($m.Key() -ne $k){throw 'rename failed'}
$m.Variant=$c.Item1
if($m.Key() -eq $k){throw 'option collision'}
$m.Variant=$b.Item1;$m.Mod='source-b'
if($m.Key() -eq $k){throw 'source collision'}
$m.Mod='source-a'
$file=Join-Path ([IO.Path]::GetTempPath()) ("resonance-"+[guid]::NewGuid()+".json")
$empty=[Collections.Generic.Dictionary[string,Resonance.Shared.Memo]]::new()
[Resonance.Shared.Archive]::Export($file,@($m))
try {
 $copy=[Resonance.Shared.Archive]::Import($file,$empty)
 if($copy[$k].Alias -ne '靠墙'){throw 'restore failed'}
 $copy[$k].Alias='新资料'
 $merged=[Resonance.Shared.Archive]::Import($file,$copy)
 if($merged.Count -ne 1 -or $merged[$k].Alias -ne '新资料'){throw 'merge failed'}
 if((Get-Content $file -Raw) -match 'Token|Shares|Excluded'){throw 'unexpected fields'}
}finally{[IO.File]::Delete($file)}
'PASS: stable option keys, source isolation, rename, import/export, merge, privacy'
