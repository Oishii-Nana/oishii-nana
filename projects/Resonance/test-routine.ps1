$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$r=[Resonance.Shared.Routine]::new()
$r.Name='见面'
$l=[Resonance.Shared.Routine[]]@($r)
if([Resonance.Shared.Routine]::Find($l,'见面',$true)){throw 'shared by default'}
$r.Shared=$true
if(![Resonance.Shared.Routine]::Find($l,'见面',$true)){throw 'missing allowed'}
$r.Shared=$false
if([Resonance.Shared.Routine]::Find($l,'见面',$true)){throw 'revoked'}
$name=''
if([Resonance.Shared.Routine]::ParseRequest('双人　见面',[ref]$name)){throw 'retired'}
if(![Resonance.Shared.Routine]::ParseRequest('组合 见面',[ref]$name) -or $name -ne '见面'){throw 'routine'}
if([Resonance.Shared.Routine]::ParseRequest('组合见面',[ref]$name)){throw 'spacing'}
$steps=[Resonance.Shared.Routine]::Parse('预设 夏日 礼服；体型 日常;等待 2；动作 挥手')
if(($steps.Kind -join ',') -ne 'Design,Body,Wait,Emote' -or $steps[2].Seconds -ne 2 -or $steps[3].Value -ne '挥手'){throw 'sequence'}
foreach($invalid in '','组合 见面','双人 见面','等待 16；挥手','等待 0；挥手','挥手；等待 2','挥手;;挥手',('等待 15;'*4+'挥手'),('挥手;'*12+'挥手')){
 $bad=$false
 try{[void][Resonance.Shared.Routine]::Parse($invalid)}catch{$bad=$true}
 if(!$bad){throw "accepted: $invalid"}
}
$r.Duo=$true
$r.Steps='挥手'
if([Resonance.Shared.Routine]::Find($l,'见面',$true)){throw 'private duo'}
$r.Shared=$true
if([Resonance.Shared.Routine]::Find($l,'见面',$true)){throw 'legacy duo must be disabled'}
$r.Shared=$false
if([Resonance.Shared.Routine]::Find($l,'见面',$true)){throw 'duo revocation'}
if(Select-String -Path "$PSScriptRoot/Resonance.Client/*.cs" -Pattern 'TellOutgoing|OutgoingDuo|PrepareRoutine\(.*Partner'){throw 'sender execution'}
'PASS: blocked legacy duo, private, authorized, revoked'