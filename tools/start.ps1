# After test.ps1: starts a run with the picked character and waits for the ship. -Ship takes the number from the log line "Added ship ... as number N".
param([int]$Ship)
$c = "$PSScriptRoot\cmd.ps1"; & $c 'call CharacterSelection StartGame' | Out-Null
for ($i = 0; $i -lt 30; $i++) { Start-Sleep 1; if ((& $c 'get BoatManager Initialized') -match 'True') { break } }; "ship ready after $i s"
if ($Ship) { & $c "call BoatManager SwitchBoat $Ship" | Out-Null; Start-Sleep 2; & $c 'board' | Out-Null; "switched to ship $Ship" }
