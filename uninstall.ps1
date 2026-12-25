# Takes FoolPacks and its packs out of the game. BepInEx itself stays. Finish or abandon a run on a pack ship first.
$ErrorActionPreference = 'Stop'; . "$PSScriptRoot\tools\common.ps1"; $g = Get-GameDir
if (Get-Process ShipOfFools -ErrorAction SilentlyContinue) { throw 'Close the game first.' }
foreach ($f in "$g\BepInEx\plugins\FoolPacks", "$g\BepInEx\plugins\DevBridge.dll", "$g\BepInEx\devbridge") { if (Test-Path $f) { Remove-Item $f -Recurse -Force; "removed $f" } }
