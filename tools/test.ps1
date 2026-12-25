# Developer loop: build both plugins, guard the save, install, restart the game, open character selection, take a picture.
# It CLOSES a running game, so never use it while someone is playing. When finished: saveguard.ps1 end, then delete DevBridge.dll from the plugins folder.
# -Steps: how far to move from the first character. -1 goes backwards to the last one, which is where the newest pack character sits.
param([string]$Shot = 'characters.png', [int]$Steps = -1)
$ErrorActionPreference = 'Stop'; . "$PSScriptRoot\common.ps1"; $g = Get-GameDir; $c = "$PSScriptRoot\cmd.ps1"
foreach ($n in 'FoolPacks', 'DevBridge') { & "$Root\build.ps1" $n; if ($LASTEXITCODE) { exit 1 } }
& "$PSScriptRoot\saveguard.ps1" end; & "$PSScriptRoot\saveguard.ps1" begin; Stop-Game
Copy-Item "$Root\bin\DevBridge.dll" "$g\BepInEx\plugins" -Force; & "$Root\install.ps1"; & "$PSScriptRoot\relaunch.ps1"
for ($i = 0; $i -lt 40; $i++) { if ((& $c 'scenes') -match 'MenuScene') { break }; Start-Sleep 1 }
Start-Sleep 2; & $c 'call Menu GoToCharacterSelectionForPlayingLocally' | Out-Null
for ($i = 0; $i -lt 15; $i++) { Start-Sleep 1; if ((& $c 'get CharacterSelection isActiveAndEnabled') -match 'True') { break } }
Start-Sleep 3; & $c 'call CharacterSelection Join KeyboardAndMouse' | Out-Null; Start-Sleep 1
$move = if ($Steps -lt 0) { 'SelectPrevious' } else { 'SelectNext' }; for ($i = 0; $i -lt [Math]::Abs($Steps); $i++) { & $c "call CharacterSelection $move P1 0" | Out-Null; Start-Sleep 1 }
Start-Sleep 1; & $c "shot $Shot" | Out-Null; Start-Sleep 1; "picture: $g\BepInEx\devbridge\$Shot"
