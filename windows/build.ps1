# Builds KeyClick.exe (a tray-only app) into .\build.
#   .\build.ps1            release build
#   .\build.ps1 -Run       build, then launch it
#   .\build.ps1 -Install   build, then copy to %LOCALAPPDATA%\Programs\KeyClick and launch
param([switch]$Run, [switch]$Install)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

dotnet publish KeyClick.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=None -o "build\publish" | Out-Host

Get-Process KeyClick -ErrorAction SilentlyContinue | Stop-Process -Force
New-Item -ItemType Directory -Force -Path "build" | Out-Null
Copy-Item "build\publish\KeyClick.exe" "build\KeyClick.exe" -Force
$exe = (Resolve-Path "build\KeyClick.exe").Path
Write-Host "Built $exe"

if ($Install) {
    $dir = Join-Path $env:LOCALAPPDATA "Programs\KeyClick"
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    $exe = Join-Path $dir "KeyClick.exe"
    Copy-Item "build\KeyClick.exe" $exe -Force
    Write-Host "Installed to $dir"
}

if ($Run -or $Install) {
    Start-Process $exe
}
