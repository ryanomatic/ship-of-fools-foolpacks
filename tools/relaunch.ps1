# Restarts the game through Steam and waits until BepInEx has loaded the plugins.
param([int]$Timeout = 60)
. "$PSScriptRoot\common.ps1"; $log = "$(Get-GameDir)\BepInEx\LogOutput.log"; Stop-Game; $t0 = Get-Date; Start-Process 'steam://rungameid/1286580'
for ($i = 0; $i -lt $Timeout; $i++) { if ((Test-Path $log) -and (Get-Item $log).LastWriteTime -gt $t0 -and (Select-String $log -Pattern 'Chainloader startup complete' -Quiet)) { "started after $i s"; break }; Start-Sleep 1 }
Select-String $log -Pattern 'FoolPacks|Error' | Select-Object -Last 15 | ForEach-Object Line
