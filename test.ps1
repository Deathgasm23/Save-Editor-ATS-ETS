param([string]$Saves) # optional: a game Documents folder, read only
$ErrorActionPreference = 'Stop'
$sdk = 'E:\programe\dotnet-sdk'
if (Test-Path $sdk) { $env:DOTNET_ROOT = $sdk; $env:PATH = "$sdk;$env:PATH" }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TSSS_SAVES = $Saves
dotnet test "$PSScriptRoot\TruckSimSaveStudio.slnx" -c Release
exit $LASTEXITCODE
