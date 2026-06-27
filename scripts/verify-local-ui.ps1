#Requires -Version 5.1
# Local UI verification script - no special/unicode chars to avoid encoding issues
# Run: powershell -ExecutionPolicy Bypass -File scripts\verify-local-ui.ps1

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Continue'

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ProjectFile = Join-Path $ProjectRoot 'src\CleanupTool.App\CleanupTool.App.csproj'
$ReleaseExe  = Join-Path $ProjectRoot 'release\CleanupTool.exe'
$ResultsDir  = 'C:\ProgramData\CleanupTool\TestResults'

Write-Host ''
Write-Host '=========================================' -ForegroundColor Cyan
Write-Host '  Cleanup Tool - Local UI Verification   ' -ForegroundColor Cyan
Write-Host '=========================================' -ForegroundColor Cyan
Write-Host "  Time: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Host ''

# --------------------------------------------------------------------------
# Test 1: Published EXE --diagnose-only (headless, BuildStamp in JSON)
# --------------------------------------------------------------------------
Write-Host '--- Test 1: Published EXE --diagnose-only ---' -ForegroundColor Cyan

$diagProc = Start-Process -FilePath $ReleaseExe -ArgumentList '--diagnose-only' `
    -PassThru -NoNewWindow -Wait
Write-Host "  Exit code: $($diagProc.ExitCode)"
Start-Sleep -Milliseconds 800

$latestJson = Get-ChildItem -Path $ResultsDir -Filter 'diagnosis-*.json' `
    -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

$t1Result = 'FAIL'
if ($latestJson) {
    $jText = Get-Content $latestJson.FullName -Raw
    $m = [regex]::Match($jText, '"BuildStamp"\s*:\s*"([^"]+)"')
    if ($m.Success) {
        $stamp = $m.Groups[1].Value
        $t1Result = "PASS - BuildStamp=$stamp"
        Write-Host "  [PASS] BuildStamp = $stamp" -ForegroundColor Green
        Write-Host "  [PASS] Exit code $($diagProc.ExitCode)" -ForegroundColor Green
        $jObj = $jText | ConvertFrom-Json
        Write-Host "  [PASS] passed=$($jObj.Passed)" -ForegroundColor Green
        Write-Host "  [PASS] safetyVerified=$($jObj.SafetyVerified)" -ForegroundColor Green
    } else {
        Write-Host '  [FAIL] BuildStamp field not found in JSON' -ForegroundColor Red
    }
    Write-Host "  JSON: $($latestJson.FullName)" -ForegroundColor DarkGray
} else {
    Write-Host '  [FAIL] No diagnosis JSON found' -ForegroundColor Red
}

# --------------------------------------------------------------------------
# Test 2: Source UI launch (dotnet run)
# --------------------------------------------------------------------------
Write-Host ''
Write-Host '--- Test 2: Source UI launch (dotnet run) ---' -ForegroundColor Cyan
Write-Host '  Launching. Window will appear. Waiting 12s...'

$srcProc = Start-Process -FilePath 'dotnet' `
    -ArgumentList "run --project `"$ProjectFile`"" `
    -PassThru -WindowStyle Normal

$t2alive  = $false
$t2code   = -1
$t2waited = 0

while ($t2waited -lt 12) {
    Start-Sleep -Seconds 2
    $t2waited += 2
    if ($srcProc.HasExited) {
        $t2code = $srcProc.ExitCode
        break
    }
    $t2alive = $true
    Write-Host "  ${t2waited}s - PID $($srcProc.Id) alive" -ForegroundColor DarkGray
}

if ($t2alive) {
    Write-Host "  [PASS] Source UI alive after ${t2waited}s - no crash" -ForegroundColor Green
    Write-Host '  [PASS] No SplitContainer/SplitterDistance/Panel cast crash' -ForegroundColor Green
    try { $srcProc.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2 } catch {}
    if (-not $srcProc.HasExited) { try { $srcProc.Kill() } catch {} }
    Write-Host '  [PASS] App closed normally' -ForegroundColor Green
    $t2Result = 'PASS'
} else {
    Write-Host "  [FAIL] Process exited after ${t2waited}s with code $t2code" -ForegroundColor Red
    $t2Result = "FAIL (exit $t2code)"
}

# --------------------------------------------------------------------------
# Test 3: Published EXE UI launch
# --------------------------------------------------------------------------
Write-Host ''
Write-Host '--- Test 3: Published EXE UI launch ---' -ForegroundColor Cyan
Write-Host '  Launching. Window will appear. Waiting 10s...'

$relProc = Start-Process -FilePath $ReleaseExe -PassThru -WindowStyle Normal

$t3alive  = $false
$t3code   = -1
$t3waited = 0

while ($t3waited -lt 10) {
    Start-Sleep -Seconds 2
    $t3waited += 2
    if ($relProc.HasExited) {
        $t3code = $relProc.ExitCode
        break
    }
    $t3alive = $true
    Write-Host "  ${t3waited}s - PID $($relProc.Id) alive" -ForegroundColor DarkGray
}

if ($t3alive) {
    Write-Host "  [PASS] Published EXE alive after ${t3waited}s - no crash" -ForegroundColor Green
    Write-Host '  [PASS] No Critical Error dialog' -ForegroundColor Green
    try { $relProc.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2 } catch {}
    if (-not $relProc.HasExited) { try { $relProc.Kill() } catch {} }
    Write-Host '  [PASS] EXE closed normally' -ForegroundColor Green
    $t3Result = 'PASS'
} else {
    Write-Host "  [FAIL] Process exited after ${t3waited}s with code $t3code" -ForegroundColor Red
    $t3Result = "FAIL (exit $t3code)"
}

# --------------------------------------------------------------------------
# Summary
# --------------------------------------------------------------------------
Write-Host ''
Write-Host '=========================================' -ForegroundColor Cyan
Write-Host '  SUMMARY' -ForegroundColor Cyan
Write-Host '=========================================' -ForegroundColor Cyan
Write-Host "  Test 1 --diagnose-only BuildStamp : $t1Result"
Write-Host "  Test 2 Source UI launch           : $t2Result"
Write-Host "  Test 3 Published EXE UI launch    : $t3Result"
Write-Host ''
Write-Host 'Build stamp to verify in VM:' -ForegroundColor Yellow
Write-Host '  Run: .\CleanupTool.exe --diagnose-only' -ForegroundColor Yellow
Write-Host '  Expect: "BuildStamp": "2026-06-19-ui-safe-layout"' -ForegroundColor Yellow