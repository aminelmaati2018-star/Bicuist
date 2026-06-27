#Requires -Version 5.1
# Publishes CleanupTool.exe (small self-contained bootstrap) + payload.zip for the website.
#
# Run: powershell -ExecutionPolicy Bypass -File scripts\publish-release.ps1
#
# With paid cert (signs bootstrap + payload EXE before zipping payload):
#   $env:AuthenticodeCertThumbprint = 'YOUR_SHA1_THUMBPRINT'
#   powershell -ExecutionPolicy Bypass -File scripts\publish-release.ps1 -Sign
#
# For SignPath: publish unsigned, then run GitHub workflow release-sign.yml

param(
    [switch]$Sign,
    [switch]$SkipWebCopy
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ProjectRoot     = Split-Path -Parent $PSScriptRoot
$AppProject      = Join-Path $ProjectRoot 'src\CleanupTool.App\CleanupTool.App.csproj'
$LauncherProject = Join-Path $ProjectRoot 'src\CleanupTool.Launcher\CleanupTool.Launcher.csproj'
$PayloadDir      = Join-Path $ProjectRoot 'release\payload'
$OutputDir       = Join-Path $ProjectRoot 'release'
$ExePath         = Join-Path $OutputDir 'CleanupTool.exe'
$PayloadExePath  = Join-Path $PayloadDir 'CleanupTool.exe'
$PayloadZip      = Join-Path $OutputDir 'payload.zip'
$WebDownloadDir  = Join-Path $ProjectRoot 'web\public\download'

Write-Host '=== Bicuist — Publish Release ===' -ForegroundColor Cyan
Write-Host ''

Write-Host '[1/4] Publishing app payload (multi-file, self-contained)…' -ForegroundColor Yellow
if (Test-Path $PayloadDir) { Remove-Item -Recurse -Force $PayloadDir }
dotnet publish $AppProject -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $PayloadDir
if ($LASTEXITCODE -ne 0) { Write-Host 'PAYLOAD PUBLISH FAILED' -ForegroundColor Red; exit 1 }

if ($Sign) {
    if (-not $env:AuthenticodeCertThumbprint) {
        Write-Host 'SIGN: AuthenticodeCertThumbprint not set.' -ForegroundColor Red
        exit 1
    }
    Write-Host '[1b/4] Signing payload CleanupTool.exe…' -ForegroundColor Yellow
    & (Join-Path $PSScriptRoot 'sign-release.ps1') -ExePaths @($PayloadExePath) -SkipWebCopy
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Write-Host '[2/4] Creating payload.zip + version…' -ForegroundColor Yellow
if (Test-Path $PayloadZip) { Remove-Item -Force $PayloadZip }
Compress-Archive -Path (Join-Path $PayloadDir '*') -DestinationPath $PayloadZip -CompressionLevel Optimal -Force
$hash = (Get-FileHash $PayloadZip -Algorithm SHA256).Hash
$zipMb = [math]::Round((Get-Item $PayloadZip).Length / 1MB, 1)
Write-Host "         payload.zip = $zipMb MB  version=$hash"

Write-Host '[3/4] Publishing bootstrap CleanupTool.exe…' -ForegroundColor Yellow
$LauncherOut = Join-Path $OutputDir 'launcher-build'
if (Test-Path $LauncherOut) { Remove-Item -Recurse -Force $LauncherOut }
dotnet publish $LauncherProject -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o $LauncherOut
if ($LASTEXITCODE -ne 0) { Write-Host 'BOOTSTRAP PUBLISH FAILED' -ForegroundColor Red; exit 1 }
Move-Item -Force (Join-Path $LauncherOut 'BicuistLauncher.exe') $ExePath
Remove-Item -Recurse -Force $LauncherOut

if ($Sign) {
    Write-Host '[3b/4] Signing bootstrap CleanupTool.exe…' -ForegroundColor Yellow
    & (Join-Path $PSScriptRoot 'sign-release.ps1') -ExePaths @($ExePath) -SkipWebCopy
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if (-not (Test-Path $ExePath)) {
    Write-Host "FAIL: EXE not found at $ExePath" -ForegroundColor Red
    exit 1
}

$info = Get-Item $ExePath
Write-Host ''
Write-Host "EXE:      $ExePath" -ForegroundColor Green
Write-Host "Size:     $([math]::Round($info.Length / 1MB, 1)) MB (bootstrap, downloads payload on first run)"
Write-Host "Modified: $($info.LastWriteTime)"
Write-Host ''
Write-Host 'SHA-256 (CleanupTool.exe):' -ForegroundColor Cyan
Get-FileHash $ExePath -Algorithm SHA256 | Format-List

Write-Host '[4/4] Copy to web/public/download…' -ForegroundColor Yellow
if (-not $SkipWebCopy -and (Test-Path (Split-Path $WebDownloadDir -Parent))) {
    New-Item -ItemType Directory -Force -Path $WebDownloadDir | Out-Null
    Get-ChildItem $WebDownloadDir -File | Where-Object { $_.Name -ne '.gitkeep' } | Remove-Item -Force
    Copy-Item -Force $ExePath (Join-Path $WebDownloadDir 'CleanupTool.exe')
    Copy-Item -Force $PayloadZip (Join-Path $WebDownloadDir 'payload.zip')
    Set-Content -Path (Join-Path $WebDownloadDir 'payload.version') -Value $hash -NoNewline
    Write-Host "Web DL:   $WebDownloadDir" -ForegroundColor Green
}
