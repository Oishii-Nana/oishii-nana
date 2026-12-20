$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$g=[Collections.Generic.HashSet[string]]::new()
foreach($type in 'b','d','c'){
 $k=$type+('1'*32);$g.Clear()
 [void]$g.Add('catalog:allowed')
 if([Resonance.Shared.Policy31]::Allow($g,$k,$false)){throw 'legacy view only'}
 if([Resonance.Shared.Policy31]::Allow($g,$k,$true) -ne ($type -ne 'c')){throw 'shared boundary'}
 [void]$g.Add("r:$k")
 if(![Resonance.Shared.Policy31]::Allow($g,$k,$false)){throw 'legacy execution'}
 [Resonance.Shared.Interaction]::Replace($g,[string[]]@())
 if([Resonance.Shared.Policy31]::Allow($g,$k,$true) -ne ($type -ne 'c')){throw 'batch'}
}
$r=[Resonance.Shared.Routine]::new()
$r.Name='test';$r.Steps='挥手'
$d=[Collections.Generic.Dictionary[guid,string]]::new()
$a=[Resonance.Shared.Access]::new()
if($a.PublishRoutine($r,$d,$d) -or !$a.PublishRoutine($r,$d,$d,$true)){throw 'routine isolation'}
$code=gc "$PSScriptRoot/Resonance.Client/ChannelControl.cs" -Raw
$names=[regex]::Matches($code,'\(XivChatType\.(\w+),')|% {$_.Groups[1].Value}
$expect=@('TellIncoming','Say','Shout','Yell','Party','CrossParty','Alliance','NoviceNetwork','FreeCompany','PvPTeam','CustomEmote')+@(1..8|%{"CrossLinkShell$_"})
if(Compare-Object $names $expect){throw 'channel set'}
'PASS: migration, shared presets, independent routine, batch, static channel allowlist'
