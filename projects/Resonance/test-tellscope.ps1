$ErrorActionPreference="Stop"
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
if([Resonance.Shared.TellScope]0 -ne "Whitelist"){throw "default"}
$n=0
foreach($scope in [Enum]::GetValues([Resonance.Shared.TellScope])){
 foreach($i in 0..15){
  $known=[bool]($i -band 8)
  $expected=$known -and ($scope.ToString() -eq "Everyone" -or ($i -band (1 -shl [int]$scope)) -ne 0)
  $actual=[Resonance.Shared.TellPolicy]::Allows($scope,$known,[bool]($i -band 1),[bool]($i -band 2),[bool]($i -band 4))
  if($actual -ne $expected){throw "scope $scope $i"}
  $n++
 }
}
if(![Resonance.Shared.TellPolicy]::Match("A",1,"A",1) -or [Resonance.Shared.TellPolicy]::Match("A",1,"A",2) -or [Resonance.Shared.TellPolicy]::Match("A",1,"B",1) -or [Resonance.Shared.TellPolicy]::Match("A",0,"A",0)){throw "identity"}
"PASS: $n scope cases + name and world checks"
