$ErrorActionPreference='Stop'
$d="$env:APPDATA\XIVLauncherCN\addon\Hooks\dev"
$rt=Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.NETCore.App" -Directory -Filter '10.*' | Sort-Object {[version]$_.Name} | Select-Object -Last 1
if(!$rt){throw 'Requires .NET 10 x64'}
$files=@(Get-ChildItem $rt.FullName -Filter '*.dll' | Where-Object { $_.Name -notlike '*.Native.dll' -and $_.Name -match '^(System.*|Microsoft.CSharp|netstandard|mscorlib)\.dll$' } | % FullName)
$files+= 'Dalamud','Dalamud.Bindings.ImGui','Lumina','Lumina.Excel','FFXIVClientStructs','InteropGenerator.Runtime','Newtonsoft.Json' | % {"$d\$_.dll"}
$refs=[Microsoft.CodeAnalysis.MetadataReference[]]($files|%{[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_)})
$trees=[Microsoft.CodeAnalysis.SyntaxTree[]](Get-ChildItem "$PSScriptRoot/Resonance.Client/*.cs","$PSScriptRoot/Resonance.Shared/*.cs"|%{[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText((Get-Content $_ -Raw),$null,$_.Name)})
$opt=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithAllowUnsafe($true)
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('Resonance',$trees,$refs,$opt)
$m=[IO.MemoryStream]::new()
$r=$c.Emit($m)
$r.Diagnostics|? Severity -ne Hidden|% ToString
if(!$r.Success){throw 'Build failed'}
$out="$PSScriptRoot/../Preview"
[IO.Directory]::CreateDirectory($out)|Out-Null
[IO.File]::WriteAllBytes("$out/Resonance.dll",$m.ToArray())
Copy-Item "$PSScriptRoot/Resonance.Client/Resonance.json" $out
"Built $out"