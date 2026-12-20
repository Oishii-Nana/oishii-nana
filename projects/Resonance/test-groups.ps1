$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
if([Resonance.Shared.LocalGroups]::Folder('礼服\春季/套装') -ne '礼服/春季'){throw 'nested path'}
if([Resonance.Shared.LocalGroups]::Folder('单件') -ne ''){throw 'root'}
if(([Resonance.Shared.LocalGroups]::Parents('A/B/C') -join ',') -ne 'A,A/B,A/B/C'){throw 'parent counts'}
if(![Resonance.Shared.LocalGroups]::Matches('A/B','A',$false)){throw 'child'}
if([Resonance.Shared.LocalGroups]::Matches('AB','A',$false)){throw 'sibling'}
if([Resonance.Shared.LocalGroups]::Matches('A/B','A',$true)){throw 'custom group'}
if([Resonance.Shared.LocalGroups]::Matches('A','',$false)){throw 'root only'}
'PASS: folders, parent selection, siblings, root and custom isolation'
