[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GameDir,
    [string]$BepInExDir = (Join-Path $GameDir 'BepInEx'),
    [string]$OutputDir = (Join-Path $PSScriptRoot 'bin')
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GameDir 'The Universim_Data/Managed'
$sdk = dotnet --list-sdks | Select-Object -Last 1
if ($sdk -notmatch '^([^ ]+) \[(.+)\]$') { throw 'Install a .NET SDK to build this mod.' }
$compiler = Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$references = @('mscorlib', 'System', 'System.Core', 'netstandard', 'Assembly-CSharp',
    'Assembly-CSharp-firstpass', 'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.UIModule',
    'UnityEngine.UI', 'UnityEngine.TextRenderingModule', 'UnityEngine.InputLegacyModule',
    'UnityEngine.AudioModule', 'UnityEngine.ImageConversionModule', 'UnityEngine.AnimationModule', 'Unity.TextMeshPro')
$arguments = foreach ($name in $references) { "-reference:$(Join-Path $managed "$name.dll")" }
$arguments += "-reference:$(Join-Path $BepInExDir 'core/BepInEx.dll')"
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$output = Join-Path $OutputDir 'BuildingUpgradeManager.dll'
$sources = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs').FullName
& dotnet $compiler -nologo -noconfig -nostdlib+ -target:library -optimize+ -deterministic+ -langversion:9 "-out:$output" $arguments $sources
if ($LASTEXITCODE) { throw 'Compilation failed.' }
Write-Output $output
