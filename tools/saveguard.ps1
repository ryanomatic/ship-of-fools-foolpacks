# Protects the player's save around test runs. "begin" keeps a copy; "end" CLOSES THE GAME and puts the copy back.
param([Parameter(Mandatory)][ValidateSet('begin', 'end')][string]$Do)
$ErrorActionPreference = 'Stop'; . "$PSScriptRoot\common.ps1"; $d = "$Root\dev\save_guard"; $flag = "$d\path.txt"; New-Item -ItemType Directory -Force $d | Out-Null
if ($Do -eq 'begin') { if (Test-Path $flag) { 'already guarded' } else { $s = Get-SaveFile; Copy-Item $s "$d\save.bin" -Force; [IO.File]::WriteAllText($flag, $s); 'save guarded' }; return }
if (Test-Path $flag) { Stop-Game; $s = [IO.File]::ReadAllText($flag); Copy-Item "$d\save.bin" $s -Force; (Get-Item $s).LastWriteTime = Get-Date; Remove-Item $flag; "save restored: $((Get-Item $s).Length) bytes" } else { 'nothing was guarded' }
