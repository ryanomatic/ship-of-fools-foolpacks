# Compiles a plugin from src\<Name> against your own copy of the game. Usage: build.ps1 [FoolPacks|DevBridge]
param([string]$Name = 'FoolPacks')
$ErrorActionPreference = 'Stop'; . "$PSScriptRoot\tools\common.ps1"
$g = Get-GameDir; $dotnet, $csc = Get-Compiler
if (-not (Test-Path "$g\BepInEx\interop\Core.dll")) { throw 'BepInEx has not prepared the game yet. Install BepInEx 6 (IL2CPP), start the game once, wait for the main menu, close it, and try again.' }
$out = "$PSScriptRoot\bin\$Name.dll"; New-Item -ItemType Directory -Force "$PSScriptRoot\bin" | Out-Null
$refs = @(); foreach ($f in Get-ChildItem "$g\dotnet\*.dll") { try { [Reflection.AssemblyName]::GetAssemblyName($f.FullName) | Out-Null; $refs += $f.FullName } catch {} }   # skips native libraries
$refs += (Get-ChildItem "$g\BepInEx\interop\*.dll").FullName
$refs += 'BepInEx.Core', 'BepInEx.Unity.IL2CPP', 'BepInEx.Unity.Common', '0Harmony', 'Il2CppInterop.Runtime', 'Il2CppInterop.Common' | ForEach-Object { "$g\BepInEx\core\$_.dll" }
$lines = @('/nostdlib+', '/target:library', '/langversion:latest', '/optimize+', '/unsafe+', '/deterministic+', "/pathmap:`"$PSScriptRoot`"=.", '/nologo', '/nowarn:1701,1702,CS0108,CS0114', "/out:`"$out`"")
$lines += $refs | ForEach-Object { "/reference:`"$_`"" }; $lines += (Get-ChildItem "$PSScriptRoot\src\$Name" -Recurse -Filter *.cs).FullName | ForEach-Object { "`"$_`"" }
$lines | Set-Content "$PSScriptRoot\bin\$Name.rsp" -Encoding utf8
& $dotnet $csc /noconfig "@$PSScriptRoot\bin\$Name.rsp"; if ($LASTEXITCODE) { exit $LASTEXITCODE }
"built $out ($((Get-Item $out).Length) bytes)"
