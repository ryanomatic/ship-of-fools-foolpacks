# Copies bin\FoolPacks.dll and the packs into the game. Usage: install.ps1 [-Pack Keiko]   (default: every pack in packs\)
param([string]$Pack = '*')
$ErrorActionPreference = 'Stop'; . "$PSScriptRoot\tools\common.ps1"; $g = Get-GameDir; $to = "$g\BepInEx\plugins\FoolPacks"
if (-not (Test-Path "$g\BepInEx\core")) { throw 'Install BepInEx 6 (IL2CPP) into the game folder first, see AGENTS.md.' }
if (-not (Test-Path "$PSScriptRoot\bin\FoolPacks.dll")) { throw 'There is no bin\FoolPacks.dll. Run build.ps1 first.' }
if (Get-Process ShipOfFools -ErrorAction SilentlyContinue) { throw 'Close the game first.' }
New-Item -ItemType Directory -Force "$to\packs" | Out-Null; Copy-Item "$PSScriptRoot\bin\FoolPacks.dll" $to -Force
foreach ($p in Get-ChildItem "$PSScriptRoot\packs" -Directory -Filter $Pack) { Copy-Item $p.FullName "$to\packs" -Recurse -Force; "installed pack $($p.Name)" }
"done: $to"
