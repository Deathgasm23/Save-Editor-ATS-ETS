# Tests, builds the portable ZIP and the installer of the version in the Desktop project, in dist\.
# Publishing is separate: create a GitHub release tagged v<version> and attach both files.
# The installed application offers the update only if the installer keeps its name.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$iscc = @('E:\programe\InnoSetup\ISCC.exe', "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 is needed: https://jrsoftware.org/isdl.php' }
& .\test.ps1
if ($LASTEXITCODE) { throw 'tests failed' }
& .\package.ps1
$version = (Get-Item 'dist\TruckSimSaveStudio\TruckSimSaveStudio.Desktop.exe').VersionInfo.ProductVersion.Split('+')[0]
& $iscc /Q "/DVersion=$version" installer.iss
if ($LASTEXITCODE) { throw 'the installer was not built' }
Get-ChildItem "dist\*$version*" | ForEach-Object { '{0}  ({1:N0} MB)' -f $_.FullName, ($_.Length / 1MB) }
