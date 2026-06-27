#Requires -Version 5.1
# Signs release EXEs with Authenticode (removes "Unknown publisher" on UAC).
#
# Requires a code signing certificate in Windows certificate store (CurrentUser\My or LocalMachine\My).
# For free OSS signing, use SignPath via .github/workflows/release-sign.yml instead.
#
# Usage:
#   $env:AuthenticodeCertThumbprint = 'YOUR_SHA1_THUMBPRINT'
#   powershell -ExecutionPolicy Bypass -File scripts\sign-release.ps1
#
# Signs bootstrap + payload by default. Or sign + publish in one step:
#   powershell -ExecutionPolicy Bypass -File scripts\publish-release.ps1 -Sign

param(
    [string[]]$ExePaths,
    [string]$Thumbprint = $env:AuthenticodeCertThumbprint,
    [switch]$SkipWebCopy
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ProjectRoot = Split-Path -Parent $PSScriptRoot

if (-not $ExePaths -or $ExePaths.Count -eq 0) {
    $ExePaths = @(
        (Join-Path $ProjectRoot 'release\CleanupTool.exe'),
        (Join-Path $ProjectRoot 'release\payload\CleanupTool.exe')
    )
}

if (-not $Thumbprint) {
    Write-Host 'No AuthenticodeCertThumbprint set.' -ForegroundColor Yellow
    Write-Host ''
    Write-Host 'Code signing certificates in your store:' -ForegroundColor Cyan
    Get-ChildItem Cert:\CurrentUser\My, Cert:\LocalMachine\My -ErrorAction SilentlyContinue |
        Where-Object { $_.HasPrivateKey -and ($_.EnhancedKeyUsageList.FriendlyName -contains 'Code Signing') } |
        ForEach-Object { Write-Host "  $($_.Subject)  Thumbprint: $($_.Thumbprint)" }
    Write-Host ''
    Write-Host 'For free signing: push to public GitHub and use SignPath — see docs\SIGNPATH_SETUP.md' -ForegroundColor Yellow
    Write-Host 'For paid cert: set $env:AuthenticodeCertThumbprint and re-run.' -ForegroundColor Yellow
    exit 1
}

$signtool = @(
    "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe",
    "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x86\signtool.exe"
) | ForEach-Object { Resolve-Path $_ -ErrorAction SilentlyContinue } | Select-Object -Last 1

if (-not $signtool) {
    Write-Host 'signtool.exe not found. Install Windows SDK (Signing Tools for Desktop Apps).' -ForegroundColor Red
    exit 1
}

$signed = @()
foreach ($exe in $ExePaths) {
    if (-not (Test-Path $exe)) {
        Write-Host "EXE not found (skipped): $exe" -ForegroundColor DarkYellow
        continue
    }

    Write-Host "Signing: $exe" -ForegroundColor Cyan
    & $signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /sha1 $Thumbprint $exe
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    $sig = Get-AuthenticodeSignature $exe
    Write-Host "  Status: $($sig.Status)" -ForegroundColor $(if ($sig.Status -eq 'Valid') { 'Green' } else { 'Yellow' })
    $signed += $exe
}

if ($signed.Count -eq 0) {
    Write-Host 'No EXEs were signed. Run scripts\publish-release.ps1 first.' -ForegroundColor Red
    exit 1
}

if (-not $SkipWebCopy) {
    $bootstrap = Join-Path $ProjectRoot 'release\CleanupTool.exe'
    $webExe = Join-Path $ProjectRoot 'web\public\download\CleanupTool.exe'
    if (($signed -contains $bootstrap) -and (Test-Path (Split-Path $webExe -Parent))) {
        Copy-Item -Force $bootstrap $webExe
        Write-Host "Copied bootstrap to: $webExe" -ForegroundColor Green
    }
}
