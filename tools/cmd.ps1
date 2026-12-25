# Sends commands to DevBridge in the running game and prints the reply. Usage: cmd.ps1 'scenes' 'list Boat'
. "$PSScriptRoot\common.ps1"; $d = "$(Get-GameDir)\BepInEx\devbridge"; New-Item -ItemType Directory -Force $d | Out-Null
Remove-Item "$d\out.txt" -ErrorAction SilentlyContinue; [IO.File]::WriteAllLines("$d\cmd.tmp", [string[]]$args); Move-Item "$d\cmd.tmp" "$d\cmd.txt" -Force
$sw = [Diagnostics.Stopwatch]::StartNew(); while (-not (Test-Path "$d\out.txt")) { if ($sw.Elapsed.TotalSeconds -gt 20) { 'no reply'; exit 1 }; Start-Sleep -Milliseconds 100 }
Get-Content "$d\out.txt"
