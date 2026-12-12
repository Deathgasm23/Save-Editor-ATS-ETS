# Tests, builds the portable ZIP and the installer of the version in the Desktop project, in dist\.
# Publishing is separate: create a GitHub release tagged v<version> and attach both files.
# The installed application offers the update only if the installer keeps its name.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$iscc = @('E:\programe\InnoSetup\ISCC.exe', "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6.7 or newer is needed: https://jrsoftware.org/isdl.php' }
$dotnet = 'E:\programe\dotnet-sdk\dotnet.exe'
if (Test-Path $dotnet) { $env:DOTNET_ROOT = Split-Path $dotnet } else { $dotnet = 'dotnet' }
& .\test.ps1
if ($LASTEXITCODE) { throw 'tests failed' }
& .\package.ps1
$version = (Get-Item 'dist\TruckSimSaveStudio\TruckSimSaveStudio.Desktop.exe').VersionInfo.ProductVersion.Split('+')[0]
& $iscc /Q "/DVersion=$version" installer.iss
if ($LASTEXITCODE) { throw 'the installing engine was not built' }
& $dotnet build src\TruckSimSaveStudio.Setup -c Release "-p:Version=$version" "-p:Engine=$PSScriptRoot\dist\engine\engine.exe" --no-incremental --nologo -v quiet
if ($LASTEXITCODE) { throw 'the installer was not built' }
Copy-Item 'src\TruckSimSaveStudio.Setup\bin\Release\net48\TruckSimSaveStudio.Setup.exe' "dist\TruckSimSaveStudio-Setup-$version.exe" -Force
Get-ChildItem "dist\*$version*" -File | ForEach-Object { '{0}  ({1:N0} MB)' -f $_.FullName, ($_.Length / 1MB) }
