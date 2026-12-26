# Run from this repository. Extract only; never modify a previous kit or the game.
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $Destination){throw 'Choose a new destination'}
$docs=Join-Path $PSScriptRoot '../../docs'
$m=@(Get-Content -LiteralPath "$docs/repo.json" -Raw|ConvertFrom-Json|Where-Object InternalName -eq 'OishiiNanaEntwine')
if($m.Count -ne 1 -or $m[0].AssemblyVersion -notmatch '^\d+\.\d+\.\d+\.\d+$'){throw 'Missing or ambiguous Entwine release'}
$version=$m[0].AssemblyVersion
$archive=Join-Path $docs "OishiiNanaEntwine-$version-zh5-source.zip"
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
try {
 foreach($e in $zip.Entries){
  # Localized search and changelog overrides are the only permitted nested files.
  if($e.FullName -cnotmatch '^(?:[A-Za-z0-9_.-]+|zh/(?:Search\.cs|SearchIndex\.cs|changelog\.json)?)$' -or $e.Name -in '.','..'){throw "Unexpected source path: $($e.FullName)"}
 }
 foreach($required in 'Build.ps1','build.json','HeelLink.cs','HeelPanel.txt','SharedPresets.cs','Test-Heel.ps1','HeelTests.cs','Entwine.tsv','Original.zip','Upstream.zip'){
  if(!($zip.GetEntry($required).Length -gt 0)){throw "Missing: $required"}
 }
}finally{$zip.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory($archive,$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination))
$build=Get-Content "$Destination/Build.ps1" -Raw
foreach($marker in 'Test-Heel.ps1','HeelLink.cs','HeelPanel.txt','companion.Heels.Tick','companion.Heels.Release','NanaPresets.Open','NanaPresets.Save','Aone'){
 if(!$build.Contains($marker)){throw "Do not publish: missing integration point $marker"}
}
"Ready: $version with Heel 2 and shared presets. See BUILD.txt before editing."
