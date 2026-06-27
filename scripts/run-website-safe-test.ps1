#Requires -Version 5.1
# Safe test on YOUR PC using ONLY the app downloaded from bicuist.com.
# No dotnet run, no copied release\ payload, no repair, no admin required.
#
# Runs read-only --diagnose-only and simulated --headless-dry-run (no system changes).
# Run after every deploy before you open the UI manually:
#   powershell -ExecutionPolicy Bypass -File scripts\run-website-safe-test.ps1

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$DownloadUrl       = 'https://bicuist.com/get'
$VersionUrl        = 'https://bicuist.com/download/payload.version'
$TestRoot          = Join-Path $env:TEMP 'bicuist-website-safe-test'
$DownloadedExe     = Join-Path $TestRoot 'CleanupTool.exe'
$ResultsFolder     = 'C:\ProgramData\CleanupTool\TestResults'
$PassCount         = 0
$FailCount         = 0

function Pass([string]$id, [string]$detail) {
    $script:PassCount++
    Write-Host "  [PASS] $id" -ForegroundColor Green
    if ($detail) { Write-Host "         $detail" -ForegroundColor DarkGreen }
}

function Fail([string]$id, [string]$detail) {
    $script:FailCount++
    Write-Host "  [FAIL] $id" -ForegroundColor Red
    if ($detail) { Write-Host "         $detail" -ForegroundColor DarkRed }
}

Write-Host ''
Write-Host '========================================================' -ForegroundColor Cyan
Write-Host '  Bicuist - Website download safe test (your PC)' -ForegroundColor Cyan
Write-Host '========================================================' -ForegroundColor Cyan
Write-Host "  Time: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Host ''
Write-Host '  SAFE: diagnose-only + headless dry-run only.' -ForegroundColor Yellow
Write-Host '  No repair. No admin. No dotnet run. No local release copy.' -ForegroundColor Yellow
Write-Host ''

# ── 1. Download bootstrap from website ────────────────────────────────────────
Write-Host '=== 1. Download from bicuist.com ===' -ForegroundColor Cyan

try {
    New-Item -ItemType Directory -Path $TestRoot -Force | Out-Null
    $remoteVer = (Invoke-WebRequest -Uri $VersionUrl -UseBasicParsing -TimeoutSec 30).Content.Trim()
    Pass '1.1.RemoteVersion' $remoteVer

    Invoke-WebRequest -Uri $DownloadUrl -OutFile $DownloadedExe -UseBasicParsing -TimeoutSec 120
    $sizeKb = [math]::Round((Get-Item $DownloadedExe).Length / 1KB, 1)
    if ($sizeKb -lt 100) { Fail '1.2.DownloadExe' "File too small ($sizeKb KB)" }
    else { Pass '1.2.DownloadExe' "$DownloadedExe ($sizeKb KB)" }
} catch {
    Fail '1.2.DownloadExe' $_.Exception.Message
    Write-Host ''
    Write-Host "WEBSITE SAFE TEST: FAILED ($FailCount)" -ForegroundColor Red
    exit 1
}

# ── 2. Diagnose-only (read-only scan) ─────────────────────────────────────────
Write-Host ''
Write-Host '=== 2. Diagnose-only (read-only, safe) ===' -ForegroundColor Cyan

$beforeDiag = Get-Date
$diagProc = Start-Process -FilePath $DownloadedExe -ArgumentList '--diagnose-only' `
    -PassThru -NoNewWindow -Wait `
    -RedirectStandardOutput (Join-Path $TestRoot 'diag-out.txt') `
    -RedirectStandardError  (Join-Path $TestRoot 'diag-err.txt')

if ($diagProc.ExitCode -eq 0) { Pass '2.1.DiagnoseExit' 'Exit 0' }
else { Fail '2.1.DiagnoseExit' "Exit $($diagProc.ExitCode)" }

$diagJson = Get-ChildItem -Path $ResultsFolder -Filter 'diagnosis-*.json' -ErrorAction SilentlyContinue |
    Where-Object { $_.LastWriteTime -ge $beforeDiag.AddSeconds(-5) } |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $diagJson) {
    Fail '2.2.DiagnoseJson' 'No diagnosis JSON created'
} else {
    Pass '2.2.DiagnoseJson' $diagJson.FullName
    $d = Get-Content $diagJson.FullName -Raw | ConvertFrom-Json

    if ($d.ScanCompleted -and $d.DiagnosisCompleted -and $d.SafetyVerified -and $d.Passed) {
        Pass '2.3.DiagnoseResult' 'scan + diagnosis + safety verified'
    } else {
        Fail '2.3.DiagnoseResult' "passed=$($d.Passed) safety=$($d.SafetyVerified)"
    }

    foreach ($flag in @('ServicesNotTouched','FoldersNotRenamed','DismNotRun','SfcNotRun','BitsNotReset','RestorePointNotCreated')) {
        if ($d.$flag -eq $true) { Pass "2.Safety.$flag" 'true' }
        else { Fail "2.Safety.$flag" 'SAFETY VIOLATION - must be true' }
    }
}

# ── 3. Headless dry-run (simulated repair, no system changes) ─────────────────
Write-Host ''
Write-Host '=== 3. Headless dry-run (simulated, safe) ===' -ForegroundColor Cyan

$beforeDry = Get-Date
$dryProc = Start-Process -FilePath $DownloadedExe -ArgumentList '--headless-dry-run' `
    -PassThru -NoNewWindow -Wait `
    -RedirectStandardOutput (Join-Path $TestRoot 'dry-out.txt') `
    -RedirectStandardError  (Join-Path $TestRoot 'dry-err.txt')

if ($dryProc.ExitCode -eq 0) { Pass '3.1.DryRunExit' 'Exit 0' }
else { Fail '3.1.DryRunExit' "Exit $($dryProc.ExitCode)" }

$dryJson = Get-ChildItem -Path $ResultsFolder -Filter 'dry-run-result-*.json' -ErrorAction SilentlyContinue |
    Where-Object { $_.LastWriteTime -ge $beforeDry.AddSeconds(-5) } |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $dryJson) {
    Fail '3.2.DryRunJson' 'No dry-run JSON created'
} else {
    Pass '3.2.DryRunJson' $dryJson.FullName
    $r = Get-Content $dryJson.FullName -Raw | ConvertFrom-Json

    if ($r.passed -eq $true) { Pass '3.3.DryRunResult' 'passed' }
    else { Fail '3.3.DryRunResult' "passed=$($r.passed)" }

    foreach ($flag in @('servicesStopped','foldersRenamed','restorePointCreated','dismExecuted','sfcExecuted','bitsResetExecuted','realSystemChanges')) {
        if ($r.$flag -eq $false) { Pass "3.Safety.$flag" 'false (no real action)' }
        else { Fail "3.Safety.$flag" 'SAFETY VIOLATION - real action may have run' }
    }
}

# ── Summary ───────────────────────────────────────────────────────────────────
Write-Host ''
Write-Host "  Total: $($PassCount + $FailCount)  Pass: $PassCount  Fail: $FailCount" -ForegroundColor White
Write-Host ''

if ($FailCount -eq 0) {
    Write-Host 'WEBSITE SAFE TEST: ALL PASSED' -ForegroundColor Green
    Write-Host 'You can open the downloaded app UI safely (scan is read-only).' -ForegroundColor Green
    Write-Host "  $DownloadedExe" -ForegroundColor DarkGreen
    exit 0
}

Write-Host 'WEBSITE SAFE TEST: FAILED - do not trust this build on your PC' -ForegroundColor Red
exit 1
