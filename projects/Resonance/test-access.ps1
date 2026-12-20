$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$a=[Resonance.Shared.Access]::new()
$d=[Collections.Generic.Dictionary[guid,string]]::new()
$b=[Collections.Generic.Dictionary[guid,string]]::new()
$id=[guid]::NewGuid()
$d[$id]='礼服';$b[$id]='日常'
$r=[Resonance.Shared.Routine]::new()
$r.Name='问好';$r.Steps='预设 礼服；等待 2；体型 日常；挥手'
$r.Shared=$true
$list=[Resonance.Shared.Routine[]]@($r)
function Count-Cards { @($a.Catalog($d,$b,$list)).Count }
if((Count-Cards) -ne 0){throw 'hidden catalog'}
if($a.Resolve('Design',$d,'礼服') -ne [guid]::Empty -or $a.Resolve('Body',$b,('#'+$id.ToString('N'))) -ne [guid]::Empty){throw 'hidden lookup'}
[void]$a.Designs.Add($id)
if((Count-Cards) -ne 1 -or $a.Resolve('Design',$d,'礼服') -ne $id -or $a.Allows('Body',$id)){throw 'kind isolation'}
[void]$a.Bodies.Add($id)
if((Count-Cards) -ne 3){throw 'visible'}
$r.Shared=$false
if((Count-Cards) -ne 2){throw 'unshared routine'}
$r.Shared=$true;$r.Duo=$true
if((Count-Cards) -ne 2){throw 'legacy duo visible'}
$r.Duo=$false
$pending=[Resonance.Shared.Routine]::Parse($r.Steps)[2]
if(!$a.Allows($pending.Kind,$id)){throw 'before wait'}
[void]$a.Bodies.Remove($id)
if($a.Allows($pending.Kind,$id) -or (Count-Cards) -ne 1){throw 'pending step after revocation'}
if(!$a.Allows('Emote',[guid]::Empty) -or [Resonance.Shared.Shortcut]::Example().Tell){throw 'defaults'}
'PASS: hidden by default, name and ID, category isolation, dependent catalog, pending permission, emotes'
