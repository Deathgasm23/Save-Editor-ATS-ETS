# Builds dist\TruckSimSaveStudio-<version>-win-x64.zip: self-contained, no .NET needed on the other PC.
# The map scanner links GPL v2 libraries, so their source (the exact commits of the NuGet packages) goes in the ZIP.
# -Download fetches those sources from GitHub when they are not in reference\gpl-sources yet.
param([switch]$Download)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$dotnet = 'E:\programe\dotnet-sdk\dotnet.exe'
if (Test-Path $dotnet) { $env:DOTNET_ROOT = Split-Path $dotnet } else { $dotnet = 'dotnet' }

$out = Join-Path $PSScriptRoot 'dist\TruckSimSaveStudio'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
foreach ($project in @(@('Desktop', $out), @('MapScanner', "$out\scanner"))) {
    & $dotnet publish "src\TruckSimSaveStudio.$($project[0])" -c Release -r win-x64 --self-contained -o $project[1] -p:DebugType=none --nologo
    if ($LASTEXITCODE) { throw "publish of $($project[0]) failed" }
}
# The project reference leaves the scanner's launcher next to the editor too; the editor only uses scanner\.
Remove-Item "$out\TruckSimSaveStudio.MapScanner.*"
if (-not (Test-Path "$out\scanner\TruckSimSaveStudio.MapScanner.exe")) { throw 'the scanner is missing' }

$packages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { "$env:USERPROFILE\.nuget\packages" }
$assets = Get-Content 'src\TruckSimSaveStudio.MapScanner\obj\project.assets.json' -Raw
$cache = New-Item -ItemType Directory -Force 'reference\gpl-sources'
$sources = New-Item -ItemType Directory -Force "$out\source\libraries"
foreach ($library in [regex]::Matches($assets, '"(TruckLib[\w.]*)/([\d.]+)": \{') | ForEach-Object { "$($_.Groups[1].Value)/$($_.Groups[2].Value)" } | Sort-Object -Unique) {
    $name, $version = $library.Split('/')
    [xml]$spec = Get-Content "$packages\$($name.ToLower())\$version\$($name.ToLower()).nuspec"
    $repository = $spec.package.metadata.repository
    $file = Join-Path $cache "$name-$version-$($repository.commit.Substring(0, 8)).zip"
    if (-not (Test-Path $file)) {
        if (-not $Download) { throw "Missing source of $name $version. Run .\package.ps1 -Download to fetch it from $($repository.url)." }
        Invoke-WebRequest "$($repository.url)/archive/$($repository.commit).zip" -OutFile "$file.part" -UseBasicParsing
        Move-Item "$file.part" $file
    }
    Copy-Item $file $sources
}
$scanner = New-Item -ItemType Directory -Force "$out\source\MapScanner"
Copy-Item 'src\TruckSimSaveStudio.MapScanner\*.cs', 'src\TruckSimSaveStudio.MapScanner\*.csproj', 'src\TruckSimSaveStudio.MapScanner\LICENSE' $scanner
Copy-Item 'THIRD_PARTY_NOTICES.md', 'PORTABLE_README.txt' $out

$version = (Get-Item "$out\TruckSimSaveStudio.Desktop.exe").VersionInfo.ProductVersion.Split('+')[0]
$zip = "dist\TruckSimSaveStudio-$version-win-x64.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive $out $zip
'{0}  ({1:N0} MB)' -f (Resolve-Path $zip), ((Get-Item $zip).Length / 1MB)
