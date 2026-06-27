#Requires -Version 5.1
# Verifies Authenticode status of release and/or website-download EXEs.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File scripts\verify-authenticode.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\verify-authenticode.ps1 -RequireValid

param(
    [switch]$RequireValid,
    [string]$BootstrapPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'release\CleanupTool.exe'),
    [string]$PayloadPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'release\payload\CleanupTool.exe'),
    [string]$WebsiteDownloadPath = (Join-Path $env:TEMP 'bicuist-website-safe-test\CleanupTool.exe')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Show-Signature([string]$label, [string]$path) {
    if (-not (Test-Path $path)) {
        Write-Host "  [SKIP] $label - not found: $path" -ForegroundColor DarkYellow
        return $null
    }

    $sig = Get-AuthenticodeSignature $path
    $signer = if ($sig.SignerCertificate) { $sig.SignerCertificate.Subject } else { $null }
    Write-Host "  $label" -ForegroundColor Cyan
    Write-Host "    Path:   $path"
    Write-Host "    Status: $($sig.Status)" -ForegroundColor $(if ($sig.Status -eq 'Valid') { 'Green' } elseif ($sig.Status -eq 'NotSigned') { 'Yellow' } else { 'Red' })
    if ($signer) { Write-Host "    Signer: $signer" }
    return $sig.Status
}

Write-Host ''
Write-Host '=== Authenticode verification ===' -ForegroundColor Cyan
Write-Host ''

$statuses = @(
    (Show-Signature 'Bootstrap (release)' $BootstrapPath),
    (Show-Signature 'Payload (release)' $PayloadPath),
    (Show-Signature 'Website download (last safe test)' $WebsiteDownloadPath)
)

$checked = $statuses | Where-Object { $_ -ne $null }
if ($RequireValid -and ($checked.Count -eq 0 -or ($checked | Where-Object { $_ -ne 'Valid' }))) {
    Write-Host ''
    Write-Host 'FAIL: One or more binaries are not Valid signed.' -ForegroundColor Red
    exit 1
}

Write-Host ''
if ($checked -contains 'Valid') {
    Write-Host 'At least one binary is Valid signed.' -ForegroundColor Green
} else {
    Write-Host 'No Valid signatures yet (expected until SignPath release workflow runs).' -ForegroundColor Yellow
}

exit 0
