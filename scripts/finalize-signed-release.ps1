#Requires -Version 5.1
# Applies SignPath-signed EXEs to release/ and web/public/download/.
# Rebuilds payload.zip after payload EXE is signed (zip hash changes).
#
# Usage (CI or local after extracting SignPath output):
#   powershell -ExecutionPolicy Bypass -File scripts\finalize-signed-release.ps1 -SignedRoot path\to\signed

param(
    [Parameter(Mandatory = $true)]
    [string]$SignedRoot,

    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot)
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ReleaseDir = Join-Path $ProjectRoot 'release'
$PayloadDir = Join-Path $ReleaseDir 'payload'
$BootstrapDest = Join-Path $ReleaseDir 'CleanupTool.exe'
$PayloadExeDest = Join-Path $PayloadDir 'CleanupTool.exe'
$PayloadZip = Join-Path $ReleaseDir 'payload.zip'
$WebDownloadDir = Join-Path $ProjectRoot 'web\public\download'

$SignedBootstrap = Join-Path $SignedRoot 'CleanupTool.exe'
$SignedPayloadExe = Join-Path $SignedRoot 'payload\CleanupTool.exe'

foreach ($src in @($SignedBootstrap, $SignedPayloadExe)) {
    if (-not (Test-Path $src)) {
        Write-Host "Missing signed file: $src" -ForegroundColor Red
        exit 1
    }
}

New-Item -ItemType Directory -Force -Path $PayloadDir | Out-Null
Copy-Item -Force $SignedBootstrap $BootstrapDest
Copy-Item -Force $SignedPayloadExe $PayloadExeDest

if (Test-Path $PayloadZip) { Remove-Item -Force $PayloadZip }
Compress-Archive -Path (Join-Path $PayloadDir '*') -DestinationPath $PayloadZip -CompressionLevel Optimal -Force
$hash = (Get-FileHash $PayloadZip -Algorithm SHA256).Hash

Set-Content -Path (Join-Path $ReleaseDir 'payload.version') -Value $hash -NoNewline

if (Test-Path (Split-Path $WebDownloadDir -Parent)) {
    New-Item -ItemType Directory -Force -Path $WebDownloadDir | Out-Null
    Get-ChildItem $WebDownloadDir -File | Where-Object { $_.Name -ne '.gitkeep' } | Remove-Item -Force
    Copy-Item -Force $BootstrapDest (Join-Path $WebDownloadDir 'CleanupTool.exe')
    Copy-Item -Force $PayloadZip (Join-Path $WebDownloadDir 'payload.zip')
    Set-Content -Path (Join-Path $WebDownloadDir 'payload.version') -Value $hash -NoNewline
}

Write-Host "payload.version = $hash" -ForegroundColor Green
Write-Host "Web download updated: $WebDownloadDir" -ForegroundColor Green

& (Join-Path $PSScriptRoot 'verify-authenticode.ps1') -RequireValid `
    -BootstrapPath $BootstrapDest `
    -PayloadPath $PayloadExeDest
