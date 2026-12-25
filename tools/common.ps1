# Shared by every script here: finds the game, a .NET SDK and the save file. Dot-source it.
$Root = Split-Path $PSScriptRoot -Parent

# The game's folder: $env:SHIP_OF_FOOLS_DIR if set, otherwise every Steam library on this PC is checked.
function Get-GameDir {
  if ($env:SHIP_OF_FOOLS_DIR) { if (Test-Path "$env:SHIP_OF_FOOLS_DIR\ShipOfFools.exe") { return $env:SHIP_OF_FOOLS_DIR }; throw "SHIP_OF_FOOLS_DIR has no ShipOfFools.exe: $env:SHIP_OF_FOOLS_DIR" }
  $libs = @(); foreach ($k in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam') { $v = Get-ItemProperty $k -ErrorAction SilentlyContinue; if ($v.SteamPath) { $libs += $v.SteamPath }; if ($v.InstallPath) { $libs += $v.InstallPath } }
  foreach ($l in @($libs)) { $f = "$l\steamapps\libraryfolders.vdf"; if (Test-Path $f) { $libs += [regex]::Matches([IO.File]::ReadAllText($f), '"path"\s+"([^"]+)"') | ForEach-Object { $_.Groups[1].Value.Replace('\\', '\') } } }
  foreach ($l in $libs) { $g = Join-Path $l 'steamapps\common\Ship of Fools'; if (Test-Path "$g\ShipOfFools.exe") { return (Resolve-Path $g).Path } }
  throw 'Ship of Fools was not found. Set the SHIP_OF_FOOLS_DIR environment variable to the folder that holds ShipOfFools.exe.'
}
# dotnet.exe and csc.dll of a .NET SDK, version 8 or newer: $env:DOTNET_ROOT, a "dotnet" folder in this repo, or the installed one.
function Get-Compiler {
  $dirs = @($env:DOTNET_ROOT, "$Root\dotnet", "$env:ProgramFiles\dotnet"); $c = Get-Command dotnet -ErrorAction SilentlyContinue; if ($c) { $dirs += Split-Path $c.Source }
  foreach ($d in $dirs) { if (-not $d -or -not (Test-Path "$d\sdk")) { continue }
    $s = Get-ChildItem "$d\sdk" -Directory | Where-Object { $_.Name -match '^(\d+)\.' -and [int]$Matches[1] -ge 8 -and (Test-Path "$($_.FullName)\Roslyn\bincore\csc.dll") } | Sort-Object { [version]($_.Name -replace '-.*') } | Select-Object -Last 1
    if ($s) { return @("$d\dotnet.exe", "$($s.FullName)\Roslyn\bincore\csc.dll") } }
  throw 'No .NET SDK 8 or newer was found. Install one, or set DOTNET_ROOT.'
}
# The player's save (the newest one, if several Steam accounts play on this PC).
function Get-SaveFile {
  $s = Get-ChildItem "$env:USERPROFILE\AppData\LocalLow\Fika Productions\ShipOfFools\1286580\*\save.bin" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
  if (-not $s) { throw 'No save file was found. Start the game once first.' }; $s.FullName
}
function Stop-Game { Get-Process ShipOfFools -ErrorAction SilentlyContinue | Stop-Process -Force -Confirm:$false; for ($i = 0; $i -lt 30 -and (Get-Process ShipOfFools -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 300 }; Start-Sleep 2 }
