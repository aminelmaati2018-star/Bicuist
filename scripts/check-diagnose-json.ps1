#Requires -Version 5.1
# Reads the newest diagnosis JSON and prints all safety fields.
# Run: powershell -ExecutionPolicy Bypass -File scripts\check-diagnose-json.ps1

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$folder = 'C:\ProgramData\CleanupTool\TestResults'

$latest = Get-ChildItem -Path $folder -Filter 'diagnosis-*.json' |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $latest) {
    Write-Host 'No diagnosis JSON found.' -ForegroundColor Red
    exit 1
}

Write-Host "File: $($latest.FullName)" -ForegroundColor Cyan
Write-Host ''

$j = Get-Content $latest.FullName -Raw | ConvertFrom-Json

Write-Host '=== Diagnosis result ===' -ForegroundColor Cyan
Write-Host "  passed:                  $($j.Passed)"
Write-Host "  scanCompleted:           $($j.ScanCompleted)"
Write-Host "  diagnosisCompleted:      $($j.DiagnosisCompleted)"
Write-Host "  logFilePath:             $($j.LogFilePath)"
Write-Host ''
Write-Host '=== Safety verification (all must be TRUE) ===' -ForegroundColor Cyan
Write-Host "  safetyVerified:          $($j.SafetyVerified)"
Write-Host "  servicesNotTouched:      $($j.ServicesNotTouched)"
Write-Host "  foldersNotRenamed:       $($j.FoldersNotRenamed)"
Write-Host "  dismNotRun:              $($j.DismNotRun)"
Write-Host "  sfcNotRun:               $($j.SfcNotRun)"
Write-Host "  bitsNotReset:            $($j.BitsNotReset)"
Write-Host "  restorePointNotCreated:  $($j.RestorePointNotCreated)"
Write-Host ''

if ($j.Diagnosis) {
    Write-Host '=== Diagnosis ===' -ForegroundColor Cyan
    Write-Host "  likelyCause:   $($j.Diagnosis.LikelyCause)"
    Write-Host "  confidence:    $($j.Diagnosis.Confidence)"
    Write-Host "  warningLevel:  $($j.Diagnosis.WarningLevel)"
    Write-Host '  evidence:'
    foreach ($e in $j.Diagnosis.Evidence) {
        Write-Host "    - $e"
    }
}

Write-Host ''

$allSafe = ($j.SafetyVerified -eq $true) -and
           ($j.ServicesNotTouched -eq $true) -and
           ($j.FoldersNotRenamed -eq $true) -and
           ($j.DismNotRun -eq $true) -and
           ($j.SfcNotRun -eq $true) -and
           ($j.BitsNotReset -eq $true) -and
           ($j.RestorePointNotCreated -eq $true)

if (($j.Passed -eq $true) -and $allSafe) {
    Write-Host 'DIAGNOSE-ONLY SAFETY: VERIFIED' -ForegroundColor Green
    Write-Host 'All safety fields are TRUE -- no repair actions ran.' -ForegroundColor Green
    exit 0
}
else {
    Write-Host 'DIAGNOSE-ONLY SAFETY: FAILED' -ForegroundColor Red
    if ($j.Passed -ne $true) {
        Write-Host '  passed is false' -ForegroundColor Red
    }
    if (-not $allSafe) {
        Write-Host '  one or more safety fields is false' -ForegroundColor Red
    }
    exit 1
}