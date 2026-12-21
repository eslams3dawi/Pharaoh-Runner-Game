param([string]$Destination = (Join-Path $PSScriptRoot 'Build/Pharaoh'), [switch]$Smoke, [switch]$Incremental)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Endless Runner Pharaoh/Assets'
$managed = Join-Path $PSScriptRoot 'output/Endless Runner Pharaoh_Data/Managed'
$compiler = dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^(\d+\.\d+\.\d+) \[(.+)\]') { Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll" }
} | Select-Object -Last 1
if (!$compiler) { throw 'Install a stable .NET SDK (8+).' }
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
$Destination = (Resolve-Path $Destination).Path
if ($Destination -eq (Join-Path $PSScriptRoot 'output')) { throw 'Keep the original player intact.' }
if (!$Incremental -or !(Test-Path "$Destination/Endless Runner Pharaoh.exe")) { Copy-Item "$PSScriptRoot/output/*" $Destination -Recurse -Force }
$data = Join-Path $Destination 'Endless Runner Pharaoh_Data'
Copy-Item "$project/StreamingAssets" $data -Recurse -Force
$refs = Get-ChildItem $managed -Filter *.dll | Where-Object { $_.Name -match '^(mscorlib|netstandard|System|System.Core|UnityEngine(\..*)?|Unity.InputSystem)\.dll$' } | ForEach-Object { "/r:$($_.FullName)" }
$src = (Get-ChildItem "$project/EndlessRunner/Scripts/*.cs").FullName
$flags = @()
if ($Smoke) { $flags += '/define:RUNNER_SMOKE' }
& dotnet $compiler /nologo /target:library /nostdlib /optimize+ /deterministic /nowarn:0649 "/out:$data/Managed/Assembly-CSharp.dll" @flags @refs @src
if ($LASTEXITCODE) { throw 'Compilation failed' }
Write-Output "Built $Destination"
