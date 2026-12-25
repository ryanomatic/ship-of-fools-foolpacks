# Restarts the game with a given save and continues its run. Needs the save guard and DevBridge, so run test.ps1 first. It CLOSES a running game.
# To make a save: sail to a map tile in a test run, quit the run, and copy save.bin somewhere safe.
param([Parameter(Mandatory)][string]$Save, [string]$Shot = 'continued.png')
$ErrorActionPreference = 'Stop'; . "$PSScriptRoot\common.ps1"; $c = "$PSScriptRoot\cmd.ps1"
if (-not (Test-Path "$Root\dev\save_guard\path.txt")) { throw 'The save guard is off. Run test.ps1 first.' }
Stop-Game; $s = [IO.File]::ReadAllText("$Root\dev\save_guard\path.txt"); Copy-Item $Save $s -Force; (Get-Item $s).LastWriteTime = Get-Date; & "$PSScriptRoot\relaunch.ps1"
for ($i = 0; $i -lt 40; $i++) { if ((& $c 'scenes') -match 'MenuScene') { break }; Start-Sleep 1 }; Start-Sleep 2
& $c 'call Menu GoToGameModeSelectionForContinuedGame' | Out-Null; Start-Sleep 2; & $c 'call Menu GoToCharacterSelectionForPlayingLocally' | Out-Null
for ($i = 0; $i -lt 15; $i++) { Start-Sleep 1; if ((& $c 'get CharacterSelection isActiveAndEnabled') -match 'True') { break } }; Start-Sleep 3
& $c 'call CharacterSelection Join KeyboardAndMouse' | Out-Null; Start-Sleep 1; & "$PSScriptRoot\start.ps1"; Start-Sleep 6; & $c "shot $Shot" | Out-Null; Start-Sleep 1; "picture: $(Get-GameDir)\BepInEx\devbridge\$Shot"
