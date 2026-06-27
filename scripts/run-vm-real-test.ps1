#Requires -Version 5.1
# Cleanup Tool - VM Real-Mode Test Script
#
# ============================================================
# WARNING: THIS SCRIPT RUNS THE REAL REPAIR ENGINE.
# ONLY RUN THIS INSIDE A WINDOWS VM WITH A SNAPSHOT TAKEN.
# NEVER RUN THIS ON YOUR MAIN PC.
# ============================================================
#
# Required before running:
#   1. Windows 10 or Windows 11 VM
#   2. Snapshot taken (so you can restore if needed)
#   3. .NET 8 SDK installed inside the VM, OR use published EXE
#   4. Open PowerShell as Administrator inside the VM
#   5. Create the confirmation file:
#      New-Item -Path "C:\ProgramData\CleanupTool\VM_TEST_CONFIRMED.txt" -Force
#   6. Then run this script

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ProjectFile = Join-Path $ProjectRoot "src\CleanupTool.App\CleanupTool.App.csproj"
$TestResultsFolder = "C:\ProgramData\CleanupTool\TestResults"
$ConfirmationFile  = "C:\ProgramData\CleanupTool\VM_TEST_CONFIRMED.txt"

# ── Large warning ─────────────────────────────────────────────────────────────

Write-Host ""
Write-Host "============================================================" -ForegroundColor Red
Write-Host "  WARNING: VM REAL-MODE TEST" -ForegroundColor Red
Write-Host "  This script runs the REAL repair engine." -ForegroundColor Red
Write-Host "  It will stop Windows Update services." -ForegroundColor Red
Write-Host "  It will rename SoftwareDistribution and catroot2." -ForegroundColor Red
Write-Host "  It will run DISM and SFC." -ForegroundColor Red
Write-Host "  ONLY run this inside a Windows VM with a snapshot." -ForegroundColor Red
Write-Host "  NEVER run this on your main PC." -ForegroundColor Red
Write-Host "============================================================" -ForegroundColor Red
Write-Host ""
Write-Host "=== Cleanup Tool - VM Real-Mode Test ===" -ForegroundColor Cyan
Write-Host "Project: $ProjectFile"
Write-Host "Time:    $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Host ""

# ── Guard: Administrator check ────────────────────────────────────────────────

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "ABORT: This script must run as Administrator." -ForegroundColor Red
    Write-Host "Open PowerShell as Administrator and run again." -ForegroundColor Red
    exit 1
}
Write-Host "Admin check: PASSED (running as administrator)" -ForegroundColor Green
Write-Host ""

# ── Guard: Confirmation file ──────────────────────────────────────────────────

Write-Host "Checking for VM confirmation file..." -ForegroundColor Yellow

if (-not (Test-Path $ConfirmationFile)) {
    Write-Host "ABORT: Confirmation file not found:" -ForegroundColor Red
    Write-Host "  $ConfirmationFile" -ForegroundColor Red
    Write-Host ""
    Write-Host "Create this file ONLY inside the VM after taking a snapshot:" -ForegroundColor Yellow
    Write-Host "  New-Item -Path `"$ConfirmationFile`" -Force" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "This guard prevents accidental real-mode execution on a main PC." -ForegroundColor Yellow
    exit 1
}

Write-Host "Confirmation file: PRESENT" -ForegroundColor Green
Write-Host "  $ConfirmationFile" -ForegroundColor Green
Write-Host ""

# ── Final confirmation prompt ─────────────────────────────────────────────────

Write-Host "This will run the REAL repair engine on this machine." -ForegroundColor Yellow
Write-Host "Confirm this is a Windows VM with a snapshot taken." -ForegroundColor Yellow
Write-Host ""
$confirm = Read-Host "Type YES to continue, anything else to abort"

if ($confirm -ne "YES") {
    Write-Host "Aborted by user." -ForegroundColor Yellow
    exit 1
}

Write-Host ""

# ── Step 1: Build ─────────────────────────────────────────────────────────────

Write-Host "Step 1: Building project..." -ForegroundColor Yellow

$buildResult = dotnet build $ProjectFile 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "BUILD FAILED:" -ForegroundColor Red
    Write-Host ($buildResult | Out-String)
    exit 1
}
Write-Host "Build: PASSED" -ForegroundColor Green
Write-Host ""

# ── Step 2: Run VM real-mode test ─────────────────────────────────────────────

Write-Host "Step 2: Running VM real-mode test..." -ForegroundColor Yellow
Write-Host "  Real repair will start. This may take several minutes." -ForegroundColor Yellow
Write-Host "  DISM alone can take 10-20 minutes." -ForegroundColor Yellow
Write-Host ""

$beforeRun = Get-Date

$proc = Start-Process -FilePath "dotnet" `
    -ArgumentList "run", "--project", $ProjectFile, "--", "--vm-real-test", "--confirm-vm-snapshot" `
    -PassThru `
    -NoNewWindow `
    -Wait

$exitCode = $proc.ExitCode

if ($exitCode -eq 0) {
    Write-Host "Process exited: $exitCode" -ForegroundColor Green
} else {
    Write-Host "Process exited: $exitCode (non-zero)" -ForegroundColor Red
}

Write-Host ""

# ── Step 3: Find newest VM result JSON ────────────────────────────────────────

Write-Host "Step 3: Reading VM test result..." -ForegroundColor Yellow

if (-not (Test-Path $TestResultsFolder)) {
    Write-Host "FAIL: TestResults folder not found." -ForegroundColor Red
    exit 1
}

$jsonFiles = @(Get-ChildItem -Path $TestResultsFolder -Filter "vm-real-result-*.json" |
    Where-Object { $_.LastWriteTime -ge $beforeRun.AddSeconds(-30) } |
    Sort-Object LastWriteTime -Descending)

if ($jsonFiles.Count -eq 0) {
    Write-Host "FAIL: No VM result JSON was created." -ForegroundColor Red
    exit 1
}

$latestJson = $jsonFiles[0].FullName
Write-Host "Result file: $latestJson" -ForegroundColor Cyan
Write-Host ""

$result = Get-Content $latestJson -Raw | ConvertFrom-Json

# ── Step 4: Print summary ─────────────────────────────────────────────────────

Write-Host "=== VM Real-Mode Test Summary ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "  App version:     $($result.appVersion)"
Write-Host "  Timestamp:       $($result.timestamp)"
Write-Host "  Windows version: $($result.windowsVersion)"
Write-Host "  OS build:        $($result.osBuild)"
Write-Host "  Admin:           $($result.isAdmin)"
Write-Host "  Repair outcome:  $($result.repairOutcome)"
Write-Host ""

# Safety guards
$guardColor = if ($result.vmSnapshotConfirmed -and $result.confirmationFilePresent) { "Green" } else { "Red" }
Write-Host "  Safety guards:" -ForegroundColor Cyan
Write-Host "    vmSnapshotConfirmed:    $($result.vmSnapshotConfirmed)" -ForegroundColor $guardColor
Write-Host "    confirmationFilePresent: $($result.confirmationFilePresent)" -ForegroundColor $guardColor
Write-Host ""

# Log file
if ($result.logFilePath) {
    $logColor = if (Test-Path $result.logFilePath) { "Green" } else { "Red" }
    Write-Host "  Log file: $($result.logFilePath)" -ForegroundColor $logColor
}
Write-Host ""

# Repair steps attempted
Write-Host "  Repair steps attempted (all must be TRUE):" -ForegroundColor Cyan

$stepChecks = @(
    @{ Name = "restorePointAttempted";         Value = $result.restorePointAttempted },
    @{ Name = "servicesStopAttempted";          Value = $result.servicesStopAttempted },
    @{ Name = "updateFoldersRenameAttempted";   Value = $result.updateFoldersRenameAttempted },
    @{ Name = "bitsResetAttempted";             Value = $result.bitsResetAttempted },
    @{ Name = "servicesRestartAttempted";       Value = $result.servicesRestartAttempted },
    @{ Name = "dismAttempted";                  Value = $result.dismAttempted },
    @{ Name = "sfcAttempted";                   Value = $result.sfcAttempted },
    @{ Name = "logGenerated";                   Value = $result.logGenerated }
)

foreach ($check in $stepChecks) {
    $name  = $check.Name
    $value = $check.Value
    if ($value) {
        Write-Host "    ${name}: true [OK]" -ForegroundColor Green
    } else {
        Write-Host "    ${name}: false <-- FAIL" -ForegroundColor Red
    }
}

Write-Host ""

# Before/after snapshot
if ($result.beforeSnapshot) {
    Write-Host "  Before snapshot:" -ForegroundColor Cyan
    Write-Host "    wuauserv:                  $($result.beforeSnapshot.wuauservStatus)"
    Write-Host "    SoftwareDistribution:      $($result.beforeSnapshot.softwareDistributionExists)"
    Write-Host "    catroot2:                  $($result.beforeSnapshot.catroot2Exists)"
    Write-Host "    PendingReboot:             $($result.beforeSnapshot.pendingRebootKeyExists)"
    Write-Host "    FreeDiskGB:                $($result.beforeSnapshot.freeDiskSpaceGb)"
    Write-Host ""
}

if ($result.afterSnapshot) {
    Write-Host "  After snapshot:" -ForegroundColor Cyan
    Write-Host "    wuauserv:                  $($result.afterSnapshot.wuauservStatus)"
    Write-Host "    SoftwareDistribution:      $($result.afterSnapshot.softwareDistributionExists)"
    Write-Host "    SoftwareDistribution.old:  $($result.afterSnapshot.softwareDistributionBackupExists)"
    Write-Host "    catroot2.old:              $($result.afterSnapshot.catroot2BackupExists)"
    Write-Host "    FreeDiskGB:                $($result.afterSnapshot.freeDiskSpaceGb)"
    Write-Host ""
}

# Errors
if ($result.errors -and @($result.errors).Count -gt 0) {
    Write-Host "  Errors:" -ForegroundColor Red
    foreach ($err in $result.errors) {
        Write-Host "    $err" -ForegroundColor Red
    }
    Write-Host ""
}

Write-Host "  JSON result: $latestJson"
Write-Host ""

# ── Step 5: Final verdict ─────────────────────────────────────────────────────

if ($result.passed -eq $true) {
    Write-Host "RESULT: PASSED" -ForegroundColor Green
    Write-Host "  All repair steps were attempted." -ForegroundColor Green
    Write-Host "  Repair outcome: $($result.repairOutcome)" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "  1. Restart the VM." -ForegroundColor Yellow
    Write-Host "  2. Check Windows Update after restart." -ForegroundColor Yellow
    Write-Host "  3. Record the Windows Update result." -ForegroundColor Yellow
    Write-Host "  4. Restore the VM snapshot if needed." -ForegroundColor Yellow
    Write-Host ""
    exit 0
} else {
    Write-Host "RESULT: FAILED" -ForegroundColor Red
    Write-Host "  Review the errors and log above before proceeding." -ForegroundColor Red
    Write-Host "  Restore the VM snapshot before retrying." -ForegroundColor Red
    Write-Host ""
    exit 1
}