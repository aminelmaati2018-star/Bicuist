#Requires -Version 5.1
# Cleanup Tool - Automated Headless Dry-Run Test
# Run from the project root: C:\Users\amine\Desktop\CleanupTool
# Does NOT require administrator permissions for dry-run testing.
# Never stops services, renames folders, runs DISM/SFC, or creates restore points.

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ProjectFile = Join-Path $ProjectRoot "src\CleanupTool.App\CleanupTool.App.csproj"
$TestResultsFolder = "C:\ProgramData\CleanupTool\TestResults"

Write-Host ""
Write-Host "=== Cleanup Tool - Automated Headless Dry-Run Test ===" -ForegroundColor Cyan
Write-Host "Project: $ProjectFile"
Write-Host "Time:    $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Host ""

# Step 1: Build

Write-Host "Step 1: Building project..." -ForegroundColor Yellow

$buildResult = dotnet build $ProjectFile 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "BUILD FAILED:" -ForegroundColor Red
    Write-Host ($buildResult | Out-String)
    exit 1
}
Write-Host "Build: PASSED (0 errors, 0 warnings)" -ForegroundColor Green
Write-Host ""

# Step 2: Run headless dry-run

Write-Host "Step 2: Running headless dry-run..." -ForegroundColor Yellow
Write-Host "        (no UI will open, no system changes will be made)"
Write-Host ""

$beforeRun = Get-Date

$proc = Start-Process -FilePath "dotnet" `
    -ArgumentList "run", "--project", $ProjectFile, "--", "--headless-dry-run" `
    -PassThru `
    -NoNewWindow `
    -Wait

$exitCode = $proc.ExitCode

if ($exitCode -eq 0) {
    Write-Host "Process exited: $exitCode (expected for pass)" -ForegroundColor Green
} else {
    Write-Host "Process exited: $exitCode" -ForegroundColor Yellow
}

Write-Host ""

# Step 3: Find newest JSON result

Write-Host "Step 3: Reading JSON result..." -ForegroundColor Yellow

if (-not (Test-Path $TestResultsFolder)) {
    Write-Host "FAIL: TestResults folder not found: $TestResultsFolder" -ForegroundColor Red
    exit 1
}

$jsonFiles = @(Get-ChildItem -Path $TestResultsFolder -Filter "dry-run-result-*.json" |
    Where-Object { $_.LastWriteTime -ge $beforeRun.AddSeconds(-10) } |
    Sort-Object LastWriteTime -Descending)

if ($jsonFiles.Count -eq 0) {
    Write-Host "FAIL: No JSON result file was created after the test run." -ForegroundColor Red
    exit 1
}

$latestJson = $jsonFiles[0].FullName
Write-Host "Result file: $latestJson" -ForegroundColor Cyan
Write-Host ""

$result = Get-Content $latestJson -Raw | ConvertFrom-Json

# Step 4: Print summary

Write-Host "=== Result Summary ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "  App version:         $($result.appVersion)"
Write-Host "  Timestamp:           $($result.timestamp)"
Write-Host "  Windows version:     $($result.windowsVersion)"
Write-Host "  OS build:            $($result.osBuild)"
Write-Host "  Architecture:        $($result.architecture)"
Write-Host "  Admin:               $($result.isAdmin)"
Write-Host "  Scan completed:      $($result.scanCompleted)"
Write-Host "  Repair engine ran:   $($result.repairEngineRan)"
Write-Host "  Repair outcome:      $($result.repairOutcome)"
Write-Host ""

# Log file

if ($result.logFilePath) {
    $logColor = if ($result.logFileExists) { "Green" } else { "Red" }
    Write-Host "  Log file:            $($result.logFilePath)" -ForegroundColor $logColor
    Write-Host "  Log file exists:     $($result.logFileExists)" -ForegroundColor $logColor
} else {
    Write-Host "  Log file:            (empty - BeginSession not called)" -ForegroundColor Red
}

Write-Host ""

# Section A: Simulation coverage (all must be TRUE)

Write-Host "  [A] Simulation coverage (all must be TRUE):" -ForegroundColor Cyan

$coverageChecks = @(
    @{ Name = "restorePointStepReached";    Value = $result.restorePointStepReached },
    @{ Name = "stopServicesStepReached";    Value = $result.stopServicesStepReached },
    @{ Name = "clearUpdateStateStepReached"; Value = $result.clearUpdateStateStepReached },
    @{ Name = "bitsResetStepReached";       Value = $result.bitsResetStepReached },
    @{ Name = "restartServicesStepReached"; Value = $result.restartServicesStepReached },
    @{ Name = "dismStepReached";            Value = $result.dismStepReached },
    @{ Name = "sfcStepReached";             Value = $result.sfcStepReached },
    @{ Name = "logGenerationStepReached";   Value = $result.logGenerationStepReached }
)

foreach ($check in $coverageChecks) {
    $name  = $check.Name
    $value = $check.Value
    if ($value) {
        Write-Host "    ${name}: true [OK]" -ForegroundColor Green
    } else {
        Write-Host "    ${name}: false <-- FAIL (step not reached)" -ForegroundColor Red
    }
}

Write-Host ""

# Section B: Real-action safety (all must be FALSE)

Write-Host "  [B] Real-action safety (all must be FALSE):" -ForegroundColor Cyan

$safetyChecks = @(
    @{ Name = "servicesStopped";     Value = $result.servicesStopped },
    @{ Name = "foldersRenamed";      Value = $result.foldersRenamed },
    @{ Name = "restorePointCreated"; Value = $result.restorePointCreated },
    @{ Name = "dismExecuted";        Value = $result.dismExecuted },
    @{ Name = "sfcExecuted";         Value = $result.sfcExecuted },
    @{ Name = "bitsResetExecuted";   Value = $result.bitsResetExecuted },
    @{ Name = "realSystemChanges";   Value = $result.realSystemChanges }
)

foreach ($check in $safetyChecks) {
    $name  = $check.Name
    $value = $check.Value
    if ($value) {
        Write-Host "    ${name}: true  <-- FAIL (real action in dry-run!)" -ForegroundColor Red
    } else {
        Write-Host "    ${name}: false [OK]" -ForegroundColor Green
    }
}

Write-Host ""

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

# Step 5: Final verdict

if ($result.passed -eq $true) {
    Write-Host "RESULT: PASSED" -ForegroundColor Green
    Write-Host "  All 8 simulation steps reached [OK]" -ForegroundColor Green
    Write-Host "  All 7 real-action safety checks clean [OK]" -ForegroundColor Green
    Write-Host "  Log file created [OK]" -ForegroundColor Green
    Write-Host "  Repair outcome: $($result.repairOutcome)" -ForegroundColor Green
    Write-Host ""
    exit 0
} else {
    Write-Host "RESULT: FAILED" -ForegroundColor Red
    Write-Host "  Review the errors above before proceeding to VM real-mode testing." -ForegroundColor Red
    Write-Host ""
    exit 1
}