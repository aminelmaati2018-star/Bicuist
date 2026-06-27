#Requires -Version 5.1
# Stages unsigned bootstrap + payload EXE for SignPath GitHub upload-artifact.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File scripts\package-signpath-artifact.ps1

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ReleaseDir = Join-Path $ProjectRoot 'release'
$ArtifactDir = Join-Path $ProjectRoot 'artifacts\unsigned-signpath'
$BootstrapSrc = Join-Path $ReleaseDir 'CleanupTool.exe'
$PayloadExeSrc = Join-Path $ReleaseDir 'payload\CleanupTool.exe'

foreach ($src in @($BootstrapSrc, $PayloadExeSrc)) {
    if (-not (Test-Path $src)) {
        Write-Host "Missing: $src - run publish-release.ps1 first." -ForegroundColor Red
        exit 1
    }
}

if (Test-Path $ArtifactDir) { Remove-Item -Recurse -Force $ArtifactDir }
New-Item -ItemType Directory -Force -Path (Join-Path $ArtifactDir 'payload') | Out-Null
Copy-Item -Force $BootstrapSrc (Join-Path $ArtifactDir 'CleanupTool.exe')
Copy-Item -Force $PayloadExeSrc (Join-Path $ArtifactDir 'payload\CleanupTool.exe')

Write-Host "SignPath artifact staged: $ArtifactDir" -ForegroundColor Green
