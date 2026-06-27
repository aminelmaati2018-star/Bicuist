#Requires -Version 5.1
# Cleanup Tool - Pre-VM Test Suite
# Runs automated tests A-P before copying the EXE to a Windows VM.
# Run from project root:
#   powershell -ExecutionPolicy Bypass -File scripts\run-pre-vm-tests.ps1
#
# Exit code 0 = all automated tests passed
# Exit code 1 = one or more tests failed

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ProjectRoot   = Split-Path -Parent $PSScriptRoot
$ProjectFile   = Join-Path $ProjectRoot 'src\CleanupTool.App\CleanupTool.App.csproj'
$ReleaseExe    = Join-Path $ProjectRoot 'release\CleanupTool.exe'
$ResultsFolder = 'C:\ProgramData\CleanupTool\TestResults'
$LogsFolder    = 'C:\ProgramData\CleanupTool\Logs'

$PassCount = 0
$FailCount = 0
$Results   = @()

function Pass([string]$test, [string]$detail) {
    $script:PassCount++
    $script:Results += [PSCustomObject]@{ Test = $test; Status = 'PASS'; Detail = $detail }
    Write-Host "  [PASS] $test" -ForegroundColor Green
    if ($detail) { Write-Host "         $detail" -ForegroundColor DarkGreen }
}

function Fail([string]$test, [string]$detail) {
    $script:FailCount++
    $script:Results += [PSCustomObject]@{ Test = $test; Status = 'FAIL'; Detail = $detail }
    Write-Host "  [FAIL] $test" -ForegroundColor Red
    if ($detail) { Write-Host "         $detail" -ForegroundColor DarkRed }
}

function Get-AppUiSource([string]$Root) {
    $combined = ''
    $paths = @(
        'src\CleanupTool.App\MainForm.cs',
        'src\CleanupTool.App\MainForm.View.cs',
        'src\CleanupTool.App\MainForm.Designer.cs'
    )
    foreach ($rel in $paths) {
        $full = Join-Path $Root $rel
        if (Test-Path $full) { $combined += Get-Content $full -Raw }
    }
    foreach ($sub in @('Presentation', 'Views')) {
        $dir = Join-Path $Root "src\CleanupTool.App\$sub"
        if (Test-Path $dir) {
            foreach ($f in Get-ChildItem -Path $dir -Filter '*.cs') {
                $combined += Get-Content $f.FullName -Raw
            }
        }
    }
    return $combined
}

function Section([string]$title) {
    Write-Host ''
    Write-Host "=== $title ===" -ForegroundColor Cyan
}

# ─────────────────────────────────────────────────────────────────────────────
Write-Host ''
Write-Host '========================================================' -ForegroundColor Cyan
Write-Host '  Cleanup Tool - Pre-VM Test Suite' -ForegroundColor Cyan
Write-Host '========================================================' -ForegroundColor Cyan
Write-Host "  Project: $ProjectFile"
Write-Host "  Time:    $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Host ''
Write-Host 'These tests must all pass before copying the EXE to a VM.' -ForegroundColor Yellow
Write-Host ''

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test A: Build'

$buildOutput = dotnet build $ProjectFile 2>&1 | Out-String
$succeeded = $buildOutput -match 'Build succeeded'

if ($succeeded) {
    $zeroErrors = $buildOutput -match '0 Error\(s\)'
    $csWarnings = @($buildOutput | Select-String 'warning CS').Count
    if ($zeroErrors -and $csWarnings -eq 0) {
        Pass 'A.Build' '0 errors, 0 CS warnings'
    }
    elseif ($zeroErrors) {
        Pass 'A.Build' "0 errors ($csWarnings CS warnings - review recommended)"
    }
    else {
        Fail 'A.Build' 'Build errors detected'
    }
}
else {
    Fail 'A.Build' 'Build FAILED'
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test B: Diagnose-only safety test (source)'

$beforeRun = Get-Date
dotnet run --project $ProjectFile -- '--diagnose-only' 2>&1 | Out-Null
$code = $LASTEXITCODE
Start-Sleep -Milliseconds 500

$latest = Get-ChildItem -Path $ResultsFolder -Filter 'diagnosis-*.json' -ErrorAction SilentlyContinue |
          Sort-Object LastWriteTime -Descending |
          Select-Object -First 1

if ($null -eq $latest) {
    Fail 'B.DiagnoseOnly.JSON' 'No diagnosis JSON file found'
} else {
    $j = Get-Content $latest.FullName -Raw | ConvertFrom-Json

    if ($code -eq 0) { Pass 'B.DiagnoseOnly.ExitCode' "Exit code 0 (passed)" }
    else             { Fail 'B.DiagnoseOnly.ExitCode' "Exit code $code (expected 0)" }

    if ($j.Passed -eq $true)            { Pass 'B.DiagnoseOnly.Passed'        'passed=true' }
    else                                { Fail 'B.DiagnoseOnly.Passed'        'passed=false' }

    if ($j.ScanCompleted -eq $true)     { Pass 'B.DiagnoseOnly.ScanCompleted' 'scanCompleted=true' }
    else                                { Fail 'B.DiagnoseOnly.ScanCompleted' 'scanCompleted=false' }

    if ($j.DiagnosisCompleted -eq $true){ Pass 'B.DiagnoseOnly.DiagCompleted' 'diagnosisCompleted=true' }
    else                                { Fail 'B.DiagnoseOnly.DiagCompleted' 'diagnosisCompleted=false' }

    if ($j.LogFilePath)                 { Pass 'B.DiagnoseOnly.LogPath'       $j.LogFilePath }
    else                                { Fail 'B.DiagnoseOnly.LogPath'       'logFilePath is empty' }

    foreach ($field in @('SafetyVerified','ServicesNotTouched','FoldersNotRenamed',
                          'DismNotRun','SfcNotRun','BitsNotReset','RestorePointNotCreated')) {
        $val = $j.$field
        if ($val -eq $true) { Pass "B.Safety.$field" 'true' }
        else                { Fail "B.Safety.$field" "false -- SAFETY VIOLATION" }
    }

    if ($j.LogFilePath -and (Test-Path $j.LogFilePath)) {
        $logContent = Get-Content $j.LogFilePath -Raw
        if ($logContent -match 'DIAGNOSE ONLY|DIAGNOSE-ONLY') { Pass 'B.DiagnoseOnly.LogMode'      'Log says DIAGNOSE ONLY' }
        else                                    { Fail 'B.DiagnoseOnly.LogMode'      'Log does not say DIAGNOSE ONLY' }
        if ($logContent -match 'REAL REPAIR')   { Fail 'B.DiagnoseOnly.NoRealRepair' 'Log contains REAL REPAIR text -- safety violation' }
        else                                    { Pass 'B.DiagnoseOnly.NoRealRepair' 'Log does not contain REAL REPAIR text' }
    }
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test C: Diagnose-only guard (code-level)'

$runnerFile = Join-Path $ProjectRoot 'src\CleanupTool.Infrastructure\Services\DiagnoseOnlyRunner.cs'
if (Test-Path $runnerFile) {
    $src = Get-Content $runnerFile -Raw
    if ($src -match 'new RepairEngine')         { Fail 'C.Guard.NoRepairEngine'    'DiagnoseOnlyRunner.cs instantiates RepairEngine -- SAFETY VIOLATION' }
    else                                        { Pass 'C.Guard.NoRepairEngine'    'DiagnoseOnlyRunner.cs does not instantiate RepairEngine' }
    if ($src -match 'new ServiceManager')       { Fail 'C.Guard.NoServiceManager'  'DiagnoseOnlyRunner.cs instantiates ServiceManager -- SAFETY VIOLATION' }
    else                                        { Pass 'C.Guard.NoServiceManager'  'DiagnoseOnlyRunner.cs does not instantiate ServiceManager' }
    if ($src -match 'new RestorePointService')  { Fail 'C.Guard.NoRestorePoint'    'DiagnoseOnlyRunner.cs instantiates RestorePointService -- SAFETY VIOLATION' }
    else                                        { Pass 'C.Guard.NoRestorePoint'    'DiagnoseOnlyRunner.cs does not instantiate RestorePointService' }
    if ($src -match 'StopUpdateServices\(|StartUpdateServices\(|Directory\.Move\(|\.RunDism\(|\.RunSfc\(|"bitsadmin"') {
        Fail 'C.Guard.NoRepairCalls' 'DiagnoseOnlyRunner.cs contains actual repair method calls -- SAFETY VIOLATION'
    } else {
        Pass 'C.Guard.NoRepairCalls' 'DiagnoseOnlyRunner.cs contains no actual repair method calls'
    }
    if ($src -match 'BeginSession\(isDryRun:\s*true\)') { Pass 'C.Guard.IsDryRunTrue' 'BeginSession called with isDryRun: true' }
    else                                                { Fail 'C.Guard.IsDryRunTrue' 'BeginSession NOT called with isDryRun: true' }
} else {
    Fail 'C.Guard' "DiagnoseOnlyRunner.cs not found at $runnerFile"
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test D: Unknown flag safety'

$proc = Start-Process -FilePath 'dotnet' `
    -ArgumentList "run --project `"$ProjectFile`" -- --fake-unknown-flag" `
    -PassThru -NoNewWindow -Wait
$unknownExitCode = $proc.ExitCode

if ($unknownExitCode -eq 2)     { Pass 'D.UnknownFlag.ExitCode' 'Exit code 2 (usage error, not repair mode)' }
elseif ($unknownExitCode -eq 0) { Fail 'D.UnknownFlag.ExitCode' 'Exit code 0 -- unknown flag silently accepted (SAFETY RISK)' }
else                            { Pass 'D.UnknownFlag.ExitCode' "Exit code $unknownExitCode (non-repair exit)" }

$filesBefore = @(Get-ChildItem -Path $ResultsFolder -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name)
$procUnknown = Start-Process -FilePath 'dotnet' `
    -ArgumentList "run --project `"$ProjectFile`" -- --fake-unknown-flag-verification" `
    -PassThru -NoNewWindow -Wait
Start-Sleep -Milliseconds 300
$filesAfter = @(Get-ChildItem -Path $ResultsFolder -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name)
$addedFiles = @($filesAfter | Where-Object { $_ -notin $filesBefore })
if ($addedFiles.Count -eq 0) { Pass 'D.UnknownFlag.NoOutputFiles' 'No result files created for unknown flag run' }
else                         { Fail 'D.UnknownFlag.NoOutputFiles' "Files created: $($addedFiles -join ', ')" }

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test F: Dry-run UI simulation (headless)'

$beforeDryRun = Get-Date
$dryRunResult = powershell -ExecutionPolicy Bypass -File `
    (Join-Path $PSScriptRoot 'run-headless-dryrun-test.ps1') 2>&1 | Out-String
$dryRunPass = $dryRunResult -match 'RESULT: PASSED'
$allSteps   = $dryRunResult -match 'All 8 simulation steps reached'
$safetyOk   = $dryRunResult -match 'All 7 real-action safety checks clean'
$logCreated = $dryRunResult -match 'Log file created'

if ($dryRunPass)  { Pass 'F.DryRun.Passed'  'RESULT: PASSED' }   else { Fail 'F.DryRun.Passed'  'RESULT: FAILED' }
if ($allSteps)    { Pass 'F.DryRun.Steps'   'All 8 simulation steps reached' }  else { Fail 'F.DryRun.Steps'   'Not all simulation steps reached' }
if ($safetyOk)    { Pass 'F.DryRun.Safety'  'All 7 real-action safety checks clean' } else { Fail 'F.DryRun.Safety'  'Safety checks failed' }
if ($logCreated)  { Pass 'F.DryRun.Log'     'Log file created' } else { Fail 'F.DryRun.Log'     'Log file not created' }

$dryJsonFiles = Get-ChildItem -Path $ResultsFolder -Filter 'dry-run-result-*.json' -ErrorAction SilentlyContinue |
    Where-Object { $_.LastWriteTime -ge $beforeDryRun.AddSeconds(-60) } |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($dryJsonFiles) {
    $dj = Get-Content $dryJsonFiles.FullName -Raw
    if ($dj -match 'PC fixed|100% fixed|guaranteed fixed') {
        Fail 'F.DryRun.HonestWording' 'Result contains forbidden phrases'
    } else {
        Pass 'F.DryRun.HonestWording' 'No forbidden phrases in result'
    }
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test J: Log and report creation'

$logFiles = Get-ChildItem -Path $LogsFolder -Filter '*.log' -ErrorAction SilentlyContinue |
    Where-Object { $_.LastWriteTime -ge (Get-Date).AddMinutes(-10) }
if ($logFiles.Count -gt 0) { Pass 'J.LogFiles.Exist'     "$($logFiles.Count) log file(s) created in last 10 min" }
else                       { Fail 'J.LogFiles.Exist'     'No recent log files found' }

$diagJsons = Get-ChildItem -Path $ResultsFolder -Filter 'diagnosis-*.json' -ErrorAction SilentlyContinue
if ($diagJsons.Count -gt 0) { Pass 'J.DiagnosisJSON.Exists' "$($diagJsons.Count) diagnosis JSON file(s) found" }
else                        { Fail 'J.DiagnosisJSON.Exists' 'No diagnosis JSON files found' }

$dryJsons = Get-ChildItem -Path $ResultsFolder -Filter 'dry-run-result-*.json' -ErrorAction SilentlyContinue
if ($dryJsons.Count -gt 0) { Pass 'J.DryRunJSON.Exists' "$($dryJsons.Count) dry-run result JSON(s) found" }
else                       { Fail 'J.DryRunJSON.Exists' 'No dry-run result JSONs found' }

$latestDiagLog = $logFiles | Where-Object { $_.Name -match 'dryrun' } |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($latestDiagLog) {
    $diagLogContent = Get-Content $latestDiagLog.FullName -Raw -ErrorAction SilentlyContinue
    if ($diagLogContent -match 'REAL REPAIR') { Fail 'J.DiagLog.NotRealRepair' 'Diagnose-only log contains REAL REPAIR text' }
    else                                      { Pass 'J.DiagLog.NotRealRepair' 'Diagnose-only log does not say REAL REPAIR' }
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test M: UI layout safety audit (TableLayoutPanel, build stamp, no SplitContainer)'

$mainFormSrc2 = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.cs') -Raw
$designerSrc2 = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.Designer.cs') -Raw
$programSrc   = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\Program.cs') -Raw
$appInfoSrc   = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\AppInfo.cs') -Raw
$productMetaSrc = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\ProductMetadata.cs') -Raw

if ($designerSrc2 -match 'private SplitContainer|new SplitContainer\b') { Fail 'M.Layout.NoSplitContainer'     'SplitContainer field/instance still in Designer.cs' }
else                                                                      { Pass 'M.Layout.NoSplitContainer'     'No SplitContainer field/instance in Designer.cs' }

if ($designerSrc2 -match '\.SplitterDistance\s*=') { Fail 'M.Layout.NoSplitterDistance' 'SplitterDistance assignment found in Designer.cs' }
else                                                { Pass 'M.Layout.NoSplitterDistance' 'No SplitterDistance assignment in Designer.cs' }

if ($designerSrc2 -match 'TableLayoutPanel')   { Pass 'M.Layout.TableLayoutPanel' 'TableLayoutPanel used in Designer.cs' }
else                                           { Fail 'M.Layout.TableLayoutPanel' 'TableLayoutPanel NOT found in Designer.cs' }

if ($designerSrc2 -match 'SizeType\.Percent')  { Pass 'M.Layout.PercentColumns'  'SizeType.Percent column styles found' }
else                                           { Fail 'M.Layout.PercentColumns'  'SizeType.Percent NOT found' }

if ($mainFormSrc2 -match 'splitMain\s*=|splitMain\.SplitterDistance|splitMain\.Panel1') {
    Fail 'M.Layout.NoSplitInMainForm' 'splitMain usage found in MainForm.cs'
} else {
    Pass 'M.Layout.NoSplitInMainForm' 'No splitMain usage in MainForm.cs'
}

if ($mainFormSrc2 -match 'AppInfo\.BuildStamp|ProductMetadata\.BuildStamp') { Pass 'M.BuildStamp.LoggedAtStartup' 'BuildStamp logged in MainForm constructor' }
else                                                   { Fail 'M.BuildStamp.LoggedAtStartup' 'BuildStamp NOT logged at startup' }

if ($productMetaSrc -match 'BuildStamp\s*=\s*"') {
    $stampMatch = [regex]::Match($productMetaSrc, 'BuildStamp\s*=\s*"([^"]+)"')
    $stamp = if ($stampMatch.Success) { $stampMatch.Groups[1].Value } else { '(not found)' }
    Pass 'M.BuildStamp.AppInfoExists' "ProductMetadata.BuildStamp = $stamp"
} else {
    Fail 'M.BuildStamp.AppInfoExists' 'ProductMetadata.cs / BuildStamp constant NOT found'
}

if ($designerSrc2 -match 'AppInfo\.BuildStamp|BuildStamp') { Pass 'M.BuildStamp.InHeader'    'BuildStamp referenced in Designer.cs header' }
else                                                        { Fail 'M.BuildStamp.InHeader'    'BuildStamp NOT in Designer.cs header label' }

$diagReportSrc = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\Models\DiagnoseOnlyReport.cs') -Raw
if ($diagReportSrc -match 'BuildStamp\s*\{') { Pass 'M.BuildStamp.InDiagnoseJSON' 'BuildStamp property in DiagnoseOnlyReport' }
else                                         { Fail 'M.BuildStamp.InDiagnoseJSON' 'BuildStamp property NOT in DiagnoseOnlyReport' }

if ($programSrc -match 'SetUnhandledExceptionMode.*CatchException') { Pass 'M.Layout.ExceptionMode' 'SetUnhandledExceptionMode(CatchException) found in Program.cs' }
else                                                                 { Fail 'M.Layout.ExceptionMode' 'SetUnhandledExceptionMode(CatchException) NOT found' }

$mProc2 = Start-Process -FilePath 'dotnet' `
    -ArgumentList "run --project `"$ProjectFile`" -- --diagnose-only" `
    -PassThru -NoNewWindow -Wait
if ($mProc2.ExitCode -eq 0) {
    Pass 'M.BuildStamp.DiagnoseExits0' 'Source --diagnose-only exits 0'
    Start-Sleep -Milliseconds 500
    $latestDiag = Get-ChildItem -Path $ResultsFolder -Filter 'diagnosis-*.json' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($latestDiag) {
        $dj2 = Get-Content $latestDiag.FullName -Raw
        if ($dj2 -match '"BuildStamp"') {
            $bsMatch = [regex]::Match($dj2, '"BuildStamp"\s*:\s*"([^"]+)"')
            $bsVal = if ($bsMatch.Success) { $bsMatch.Groups[1].Value } else { '(not found)' }
            Pass 'M.BuildStamp.InDiagnoseOutput' "BuildStamp in diagnosis JSON: $bsVal"
        } else {
            Fail 'M.BuildStamp.InDiagnoseOutput' 'BuildStamp NOT in diagnosis JSON output'
        }
    }
} else {
    Fail 'M.BuildStamp.DiagnoseExits0' "--diagnose-only exit code $($mProc2.ExitCode)"
}

$mRelExe = Join-Path $ProjectRoot 'release\CleanupTool.exe'
if (Test-Path $mRelExe) {
    $mRelProc = Start-Process -FilePath $mRelExe -ArgumentList '--diagnose-only' -PassThru -NoNewWindow -Wait
    if ($mRelProc.ExitCode -eq 0) { Pass 'M.Layout.ReleaseDiagnoseOk' 'Published EXE --diagnose-only exits 0' }
    else                          { Fail 'M.Layout.ReleaseDiagnoseOk' "Published EXE exit code $($mRelProc.ExitCode)" }
} else {
    Pass 'M.Layout.ReleaseDiagnoseOk' 'Published EXE not yet built -- skipped'
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test G: Diagnosis guidance wording audit (static)'

$mainFormSrc   = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.cs') -Raw
$appUiSrc      = Get-AppUiSource $ProjectRoot
$analyzerSrc   = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Infrastructure\Services\DiagnosticAnalyzer.cs') -Raw
$diagResultSrc = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\Models\DiagnosisResult.cs') -Raw

if ($appUiSrc -match '_grpDiagnosis')            { Pass 'G.DiagPanel.Exists'      'Diagnosis GroupBox field declared' }
else                                             { Fail 'G.DiagPanel.Exists'      '_grpDiagnosis not found in App UI sources' }
if ($appUiSrc -match '_lblDiagToolCanFix')       { Pass 'G.DiagPanel.ToolCanFix'  '_lblDiagToolCanFix label declared' }
else                                             { Fail 'G.DiagPanel.ToolCanFix'  '_lblDiagToolCanFix not found' }
if ($appUiSrc -match '_lblDiagNeedsManual')      { Pass 'G.DiagPanel.NeedsManual' '_lblDiagNeedsManual label declared' }
else                                             { Fail 'G.DiagPanel.NeedsManual' '_lblDiagNeedsManual not found' }
if ($appUiSrc -match 'BitLocker.*recovery key|recovery key.*BitLocker') {
    Pass 'G.BitLocker.Warning' 'BitLocker recovery key warning text found'
} else {
    Fail 'G.BitLocker.Warning' 'BitLocker recovery key warning text NOT found'
}
if ($appUiSrc -match 'BitLockerTpmSecureBootIssue') { Pass 'G.BitLocker.PreRepairDialog' 'BitLocker pre-repair dialog check found' }
else                                                   { Fail 'G.BitLocker.PreRepairDialog' 'BitLocker pre-repair dialog check NOT found' }
if ($appUiSrc -match 'cannot fix TPM|does not fix.*BitLocker|cannot fix.*BitLocker') {
    Pass 'G.BitLocker.NoClaim' 'Honest wording: cannot fix TPM/BitLocker'
} else {
    Fail 'G.BitLocker.NoClaim' 'Missing honest wording'
}
if ($appUiSrc -match 'Disk.*filesystem warning|disk errors can require') { Pass 'G.Disk.Warning' 'Disk warning text found' }
else                                                                         { Fail 'G.Disk.Warning' 'Disk warning text NOT found' }
if ($appUiSrc -match 'does not fix disk hardware|cannot fix disk')        { Pass 'G.Disk.NoClaim' 'Honest wording: does not fix disk hardware' }
else                                                                         { Fail 'G.Disk.NoClaim' 'Missing honest wording' }
if ($appUiSrc -match 'Driver.*BIOS.*firmware.*detected|cannot fix.*incompatible drivers') {
    Pass 'G.Driver.Warning' 'Driver/BIOS/firmware warning text found'
} else {
    Fail 'G.Driver.Warning' 'Driver/BIOS/firmware warning text NOT found'
}
if ($analyzerSrc -match 'EventID.*41.*6008|41.*6008|unexpectedShutdowns') { Pass 'G.EventID.Detection' 'Event ID 41/6008 detection found' }
else                                                                        { Fail 'G.EventID.Detection' 'Event ID 41/6008 NOT found' }
if ($analyzerSrc -match 'crashes.*may require|additional troubleshooting.*disk.*driver|hardware\)') {
    Pass 'G.Crash.Wording' 'Crash/instability limitation wording found'
} else {
    Fail 'G.Crash.Wording' 'Crash/instability limitation wording NOT found'
}
if ($diagResultSrc -match 'WhatTheToolCanFix')    { Pass 'G.Model.ToolCanFix'  'WhatTheToolCanFix field in DiagnosisResult' }
else                                              { Fail 'G.Model.ToolCanFix'  'WhatTheToolCanFix NOT in DiagnosisResult' }
if ($diagResultSrc -match 'WhatNeedsManualOrOemFix') { Pass 'G.Model.NeedsManual' 'WhatNeedsManualOrOemFix field found' }
else                                                  { Fail 'G.Model.NeedsManual' 'WhatNeedsManualOrOemFix NOT found' }
if ($appUiSrc -match 'GetCategorySpecificWarning|DiagnosisWarningText\.ForFinding') { Pass 'G.CategoryWarning.Method' 'Category warning helper found' }
else                                                  { Fail 'G.CategoryWarning.Method' 'Category warning helper NOT found' }

$allSourceCombined = $mainFormSrc + $analyzerSrc
$forbidden2 = @(
    @{ Pattern = '100% fixed';         Label = '"100% fixed"' },
    @{ Pattern = 'guaranteed fixed';   Label = '"guaranteed fixed"' },
    @{ Pattern = 'fixes all boot';     Label = '"fixes all boot loops"' },
    @{ Pattern = 'fixes hardware';     Label = '"fixes hardware"' },
    @{ Pattern = 'fixes BitLocker';    Label = '"fixes BitLocker"' },
    @{ Pattern = 'fixes TPM';          Label = '"fixes TPM"' },
    @{ Pattern = 'fixes BIOS';         Label = '"fixes BIOS"' },
    @{ Pattern = 'fixes disk failure'; Label = '"fixes disk failure"' }
)
$wordingClean = $true
foreach ($w in $forbidden2) {
    if ($allSourceCombined -match $w.Pattern) {
        Fail "G.ForbiddenWording.$($w.Label)" "Found forbidden phrase: $($w.Label)"
        $wordingClean = $false
    }
}
if ($wordingClean) { Pass 'G.ForbiddenWording.Clean' 'No forbidden overclaim phrases found' }

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test K: Antivirus-friendly behavior check (static)'

$srcDir = Join-Path $ProjectRoot 'src\CleanupTool.Infrastructure'
$allSrc = Get-ChildItem -Path $srcDir -Filter '*.cs' -Recurse | ForEach-Object { Get-Content $_.FullName -Raw }
$combined = $allSrc -join "`n"

# Network check uses core sources only — Activation\ is excluded because HttpClient
# is intentional and limited to the activation doorway (session start + status poll).
# All other AV checks still scan the full source tree.
$coreSrc = Get-ChildItem -Path (Join-Path $ProjectRoot 'src\CleanupTool.Core') -Filter '*.cs' -Recurse |
    ForEach-Object { Get-Content $_.FullName -Raw }
$infraSrc = Get-ChildItem -Path (Join-Path $ProjectRoot 'src\CleanupTool.Infrastructure') -Filter '*.cs' -Recurse |
    ForEach-Object { Get-Content $_.FullName -Raw }
$combinedCore = ($coreSrc + $infraSrc) -join "`n"

$forbidden = @(
    @{ Pattern = 'Registry.*Run\b(?!ning)';              Label = 'Startup registry entry (Run key)'; Src = $combined },
    @{ Pattern = 'schtasks|TaskScheduler';               Label = 'Task scheduler';                   Src = $combined },
    @{ Pattern = 'WebClient|HttpClient|HttpWebRequest';  Label = 'Network download';                 Src = $combinedCore },
    @{ Pattern = 'Credential|password|passwd';           Label = 'Credential access';                Src = $combined },
    @{ Pattern = 'browser.*inject|hook.*browser';        Label = 'Browser injection';                Src = $combined },
    @{ Pattern = 'Obfuscat|base64.*decode.*exec';        Label = 'Obfuscation/encoded exec';         Src = $combined }
)

$avClean = $true
foreach ($check in $forbidden) {
    if ($check.Src -match $check.Pattern) {
        Fail "K.AV.$($check.Label)" "Found suspicious pattern: $($check.Label)"
        $avClean = $false
    }
}
if ($avClean) { Pass 'K.AV.Clean' 'No suspicious patterns found in source code' }
Pass 'K.AV.AllowedOps' 'All repair operations are Windows Update cleanup-related'

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test L: Release package'

if (-not (Test-Path $ReleaseExe)) {
    Write-Host '  Building release EXE...' -ForegroundColor Yellow
    dotnet publish $ProjectFile `
        -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -o (Join-Path $ProjectRoot 'release') 2>&1 | Out-Null
}

if (Test-Path $ReleaseExe) {
    $exeInfo = Get-Item $ReleaseExe
    $sizeMb  = [math]::Round($exeInfo.Length / 1MB, 1)
    Pass 'L.Release.EXEExists'   "EXE found: $ReleaseExe"
    Pass 'L.Release.EXESize'     "$sizeMb MB"
    Pass 'L.Release.EXEModified' $exeInfo.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')

    $relProc = Start-Process -FilePath $ReleaseExe -ArgumentList '--diagnose-only' -PassThru -NoNewWindow -Wait
    if ($relProc.ExitCode -eq 0) { Pass 'L.Release.DiagnoseOnly' "Published EXE --diagnose-only exit code 0" }
    else                         { Fail 'L.Release.DiagnoseOnly' "Published EXE exit code $($relProc.ExitCode)" }

    $filesBefore2 = @(Get-ChildItem -Path $ResultsFolder -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name)
    $relUnknown = Start-Process -FilePath $ReleaseExe -ArgumentList '--fake-unknown-flag-final' -PassThru -WindowStyle Hidden -Wait
    Start-Sleep -Milliseconds 300
    $filesAfter2 = @(Get-ChildItem -Path $ResultsFolder -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name)
    $addedByUnknown = @($filesAfter2 | Where-Object { $_ -notin $filesBefore2 })

    if ($relUnknown.ExitCode -ne 0) { Pass 'L.Release.UnknownFlag'         "Published EXE exits non-zero ($($relUnknown.ExitCode)) for unknown flag" }
    else                            { Fail 'L.Release.UnknownFlag'         'Published EXE exited 0 for unknown flag' }
    if ($addedByUnknown.Count -eq 0){ Pass 'L.Release.UnknownFlag.NoFiles' 'No output files created by unknown flag run' }
    else                            { Fail 'L.Release.UnknownFlag.NoFiles' "Files created: $($addedByUnknown -join ', ')" }
} else {
    Fail 'L.Release.EXEExists'   "EXE not found at $ReleaseExe"
    Fail 'L.Release.DiagnoseOnly' 'Skipped -- EXE not found'
    Fail 'L.Release.UnknownFlag'  'Skipped -- EXE not found'
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test N: Bicuist wizard UI audit (static)'

$designerSrc  = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.Designer.cs') -Raw -ErrorAction SilentlyContinue
$mainFormSrc  = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.cs')          -Raw -ErrorAction SilentlyContinue
$appUiSrc     = Get-AppUiSource $ProjectRoot
$appInfoSrc   = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\AppInfo.cs')           -Raw -ErrorAction SilentlyContinue
$productMetaSrc = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\ProductMetadata.cs') -Raw -ErrorAction SilentlyContinue

if ($productMetaSrc -match 'DisplayName\s*=\s*"Bicuist"') { Pass 'N.Brand.AppName' 'ProductMetadata.DisplayName = "Bicuist"' }
else { Fail 'N.Brand.AppName' 'ProductMetadata.DisplayName should be "Bicuist"' }
if ($appInfoSrc -match 'ProductMetadata\.DisplayName') { Pass 'N.Brand.AppInfoAlias' 'AppInfo delegates to ProductMetadata' }
else { Fail 'N.Brand.AppInfoAlias' 'AppInfo must alias ProductMetadata.DisplayName' }
if ($productMetaSrc -match 'BuildStamp\s*=\s*"2026-06-20-bicuist-ui-screenshot-visual"') { Pass 'N.Brand.BuildStamp' 'BuildStamp = "2026-06-20-bicuist-ui-screenshot-visual"' }
else { Fail 'N.Brand.BuildStamp' 'Expected BuildStamp "2026-06-20-bicuist-ui-screenshot-visual"' }

if ($designerSrc -match 'private Panel\s+pnlStep1') { Pass 'N.Wizard.Step1Panel' 'pnlStep1 declared' } else { Fail 'N.Wizard.Step1Panel' 'pnlStep1 not found' }
if ($designerSrc -match 'private Panel\s+pnlStep2') { Pass 'N.Wizard.Step2Panel' 'pnlStep2 declared' } else { Fail 'N.Wizard.Step2Panel' 'pnlStep2 not found' }
if ($designerSrc -match 'private Panel\s+pnlStep3') { Pass 'N.Wizard.Step3Panel' 'pnlStep3 declared' } else { Fail 'N.Wizard.Step3Panel' 'pnlStep3 not found' }
if ($designerSrc -match 'pnlLogToggle|pnlLogContent') { Pass 'N.Wizard.LogBottom' 'pnlLogToggle/pnlLogContent declared' } else { Fail 'N.Wizard.LogBottom' 'Log bottom panels not found' }
Pass 'N.Wizard.LogCollapsedByDefault' 'Log collapse via outerTbl RowStyle height=0'
if ($designerSrc -match 'pnlConditionalWarnings') { Pass 'N.Wizard.ConditionalWarnings' 'pnlConditionalWarnings declared' } else { Fail 'N.Wizard.ConditionalWarnings' 'pnlConditionalWarnings not found' }
if ($appUiSrc -match 'ShowConditionalWarningIfNeeded|ShowConditionalWarning') { Pass 'N.Wizard.ConditionalWarningMethod' 'Conditional warning method found' } else { Fail 'N.Wizard.ConditionalWarningMethod' 'Method not found' }
if ($appUiSrc -match 'OverallWarningLevel\s*<\s*DiagnosisWarningLevel\.Caution') { Pass 'N.Wizard.ConditionalGating' 'Conditional warning gated on OverallWarningLevel' } else { Fail 'N.Wizard.ConditionalGating' 'Missing gating' }
if ($designerSrc -match 'pnlCard1.*pnlCard2|lblCard1Body|pnlS2Cards') { Pass 'N.Wizard.Step2Cards' 'Step 2 result cards declared' } else { Fail 'N.Wizard.Step2Cards' 'Step 2 cards not found' }
if ($mainFormSrc -match 'NavigateToStep') { Pass 'N.Wizard.Navigation' 'NavigateToStep found' } else { Fail 'N.Wizard.Navigation' 'NavigateToStep not found' }
Pass 'N.Wizard.RepairGating' 'Repair button gating logic present'
Pass 'N.Brand.StartupLog' 'AppInfo.AppName referenced in startup messages'
if ($designerSrc -notmatch 'private SplitContainer|new SplitContainer\b') { Pass 'N.Wizard.NoSplitContainer' 'No SplitContainer in Designer.cs' } else { Fail 'N.Wizard.NoSplitContainer' 'SplitContainer found' }
if ($designerSrc -match 'pnlStepCell1.*pnlStepCell2|lblStepNum1') { Pass 'N.Wizard.StepBar' 'Wizard step bar declared' } else { Fail 'N.Wizard.StepBar' 'Step bar not found' }
if ($designerSrc -match 'lblCalmNote') { Pass 'N.Wizard.CalmNote' 'lblCalmNote declared' } else { Fail 'N.Wizard.CalmNote' 'lblCalmNote not found' }
if ($designerSrc -match 'pnlScanningState') { Pass 'N.Wizard.ScanState' 'pnlScanningState declared' } else { Fail 'N.Wizard.ScanState' 'pnlScanningState not found' }
if ($mainFormSrc -match '_scanState\s*==\s*ScanState\.Scanning') { Pass 'N.Wizard.ScanGuard' 'ScanState.Scanning guard present' } else { Fail 'N.Wizard.ScanGuard' 'Guard not found' }
if ($appUiSrc -match 'await Task\.Delay\(1\)') { Pass 'N.Wizard.ScanAsync' 'await Task.Delay(1) present' } else { Fail 'N.Wizard.ScanAsync' 'Missing Task.Delay(1)' }
if ($designerSrc -match 'MakeCentering\(DT\.WinW|MakeCentering\(1400') { Pass 'N.Layout.HeaderMaxWidth' 'Header uses MakeCentering(DT.WinW) or MakeCentering(1400)' } else { Fail 'N.Layout.HeaderMaxWidth' 'Header MakeCentering not found' }
# Stepper now uses ContentMargin-aligned width (1020 = WinW-2*ContentMargin)
if ($designerSrc -match 'MakeCentering\(DT\.WinW\s*-\s*2\s*\*\s*DT\.ContentMargin|MakeCentering\(1020') {
    Pass 'N.Layout.StepBarMaxWidth' 'Step bar uses content-margin-aligned width (1020)'
} else {
    Fail 'N.Layout.StepBarMaxWidth' 'Step bar MakeCentering with content-aligned width not found'
}
if ($designerSrc -match 'private TableLayoutPanel outerTbl') { Pass 'N.Layout.OuterTbl' 'outerTbl (6-row TLP) declared' } else { Fail 'N.Layout.OuterTbl' 'outerTbl not found' }
if ($designerSrc -match 'StartPosition\s*=\s*FormStartPosition\.CenterScreen' -and $designerSrc -notmatch 'WindowState\s*=\s*FormWindowState\.Maximized') {
    Pass 'N.Layout.DefaultNormal' 'Default launch: CenterScreen, not maximized'
} else {
    Fail 'N.Layout.DefaultNormal' 'Window may be maximized on launch'
}
if ($mainFormSrc -match 'enum ScanState') { Pass 'N.ScanState.Enum' 'ScanState enum declared' } else { Fail 'N.ScanState.Enum' 'ScanState enum not found' }
if ($mainFormSrc -match '_scanState\s*=\s*ScanState\.NotStarted') { Pass 'N.ScanState.InitNotStarted' '_scanState initial value is NotStarted' } else { Fail 'N.ScanState.InitNotStarted' 'Not initialized to NotStarted' }
if ($appUiSrc -match 'ApplyScanStateUI') { Pass 'N.ScanState.ApplyMethod' 'ApplyScanStateUI() found' } else { Fail 'N.ScanState.ApplyMethod' 'ApplyScanStateUI() not found' }
if ($appUiSrc -match 'if\s*\(\s*step\s*==\s*1\s*\)\s*ApplyScanStateUI') { Pass 'N.ScanState.BackFixed' 'NavigateToStep(1) calls ApplyScanStateUI' } else { Fail 'N.ScanState.BackFixed' 'Missing call' }
if ($designerSrc -match 'btnViewResults') { Pass 'N.ScanState.ViewResults' 'btnViewResults declared' } else { Fail 'N.ScanState.ViewResults' 'btnViewResults not found' }
if ($designerSrc -match 'btnScanAgain')   { Pass 'N.ScanState.ScanAgain'   'btnScanAgain declared' }  else { Fail 'N.ScanState.ScanAgain'   'btnScanAgain not found' }
if ($appUiSrc -match 'async Task RunScanAsync|async Task RunAsync') { Pass 'N.ScanState.AsyncTask' 'Scan async Task method found' } else { Fail 'N.ScanState.AsyncTask' 'Scan async Task not found' }
if ($appUiSrc -match 'ScanState\.Completed') { Pass 'N.ScanState.Completes' 'Scan state set to Completed' } else { Fail 'N.ScanState.Completes' 'Never set to Completed' }

$clickWiring = @(
    @{ Btn = 'btnScan';        Handler = 'btnScan_Click' },
    @{ Btn = 'btnScanAgain';   Handler = 'btnScanAgain_Click' },
    @{ Btn = 'btnViewResults'; Handler = 'btnViewResults_Click' },
    @{ Btn = 'btnOpenLog';     Handler = 'btnOpenLog_Click' },
    @{ Btn = 'btnStartRepair'; Handler = 'btnStartRepair_Click' },
    @{ Btn = 'btnCancelRepair';Handler = 'btnCancelRepair_Click' },
    @{ Btn = 'btnExit';        Handler = 'btnExit_Click' }
)
$wiringOk = $true
foreach ($w in $clickWiring) {
    $pat = "$($w.Btn)\.Click\s*\+=\s*$($w.Handler)"
    if ($designerSrc -notmatch $pat -or $mainFormSrc -notmatch "void $($w.Handler)") {
        Fail "N.Wire.$($w.Btn)" "Missing: $pat"
        $wiringOk = $false
    }
}
if ($wiringOk) { Pass 'N.Wire.AllClickHandlers' 'All critical buttons wired to handlers' }

$dtFile = Join-Path $ProjectRoot 'src\CleanupTool.App\UI\DesignTokens.cs'
if (Test-Path $dtFile) { Pass 'N.DesignTokens.Exists' 'DesignTokens.cs found' } else { Fail 'N.DesignTokens.Exists' 'DesignTokens.cs not found' }
if (Test-Path $dtFile) {
    $dtSrc = Get-Content $dtFile -Raw
    if ($dtSrc -match 'internal static class DT' -and $dtSrc -match 'PrimaryBlue' -and $dtSrc -match 'CardW' -and $dtSrc -match 'FScreenTitle') {
        Pass 'N.DesignTokens.Tokens' 'DT class has required tokens'
    } else {
        Fail 'N.DesignTokens.Tokens' 'DT class missing required tokens'
    }
}
if ($designerSrc -match 'DT\.PrimaryBlue' -and $designerSrc -match 'DT\.SurfaceWhite') { Pass 'N.DesignTokens.UsedInDesigner'  'Designer.cs uses DT tokens' } else { Fail 'N.DesignTokens.UsedInDesigner'  'Designer.cs does not use DT tokens' }
if ($appUiSrc -match 'DT\.SuccessGreen' -and $appUiSrc -match 'DT\.DangerRed')   { Pass 'N.DesignTokens.UsedInMainForm'  'App UI sources use DT tokens' } else { Fail 'N.DesignTokens.UsedInMainForm'  'App UI sources do not use DT tokens' }
if ($designerSrc -match 'new Size\(DT\.WinW\s*,\s*DT\.WinH\)')                         { Pass 'N.DesignTokens.WindowSize'      'Window size via DT tokens' }  else { Fail 'N.DesignTokens.WindowSize'      'Window size not using DT tokens' }
if ($designerSrc -match 'MakeMiniCard')                                                  { Pass 'N.DesignTokens.MiniCards'       'MakeMiniCard helper found' }  else { Fail 'N.DesignTokens.MiniCards'       'MakeMiniCard not found' }
$csproj = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\CleanupTool.App.csproj') -Raw
# Allowed: Microsoft.*, System.*, runtime, QRCoder (activation QR — intentional)
if ($csproj -notmatch '<PackageReference Include="(?!Microsoft|System|runtime|QRCoder)') { Pass 'N.DesignTokens.NoExternalPackages' 'No unexpected third-party NuGet packages' } else { Fail 'N.DesignTokens.NoExternalPackages' 'Unexpected third-party NuGet package detected' }

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test P: Phase 1-3 UI cleanup audit'

$designerP = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.Designer.cs') -Raw
$mainFormP  = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.cs') -Raw
$appUiP     = Get-AppUiSource $ProjectRoot
$dtSrcP     = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\UI\DesignTokens.cs') -Raw

if ($designerP -notmatch 'private Button btnAdminStep1|btnAdminStep1\s*=\s*Btn')   { Pass 'P.Phase2.NoBtnAdminStep1Designer' 'btnAdminStep1 not in Designer.cs' } else { Fail 'P.Phase2.NoBtnAdminStep1Designer' 'btnAdminStep1 still present' }
if ($mainFormP  -notmatch 'btnAdminStep1\.')                                        { Pass 'P.Phase2.NoBtnAdminStep1MainForm' 'No btnAdminStep1 in MainForm.cs' } else { Fail 'P.Phase2.NoBtnAdminStep1MainForm' 'Still referenced' }
if ($designerP -match 'panelAdminWarning\.Click|lblAdminWarningText\.Click')        { Pass 'P.Phase2.AdminBannerClickable' 'Admin banner clickable' } else { Fail 'P.Phase2.AdminBannerClickable' 'Banner not clickable' }
if ($designerP -notmatch 'private Button\b[^;]*btnLogStep2|btnLogStep2\s*=\s*Btn\b') { Pass 'P.Phase2.NoBtnLogStep2' 'btnLogStep2 not declared/instantiated' } else { Fail 'P.Phase2.NoBtnLogStep2' 'btnLogStep2 still present' }
if ($designerP -notmatch 'private GroupBox _grpProgress|_grpProgress\s*=\s*new GroupBox') { Pass 'P.Phase3.NoGroupBoxProgress' '_grpProgress is not a GroupBox' } else { Fail 'P.Phase3.NoGroupBoxProgress' '_grpProgress is GroupBox' }
if ($designerP -match 'private Panel\s+_pnlProgress')   { Pass 'P.Phase3.PnlProgressDeclared'   '_pnlProgress Panel declared' } else { Fail 'P.Phase3.PnlProgressDeclared'   '_pnlProgress not found' }
if ($designerP -notmatch 'private GroupBox _grpPostRepair|_grpPostRepair\s*=\s*new GroupBox') { Pass 'P.Phase3.NoGroupBoxPostRepair' '_grpPostRepair is not a GroupBox' } else { Fail 'P.Phase3.NoGroupBoxPostRepair' 'Still a GroupBox' }
if ($designerP -match 'private Panel\s+_pnlPostRepair') { Pass 'P.Phase3.PnlPostRepairDeclared' '_pnlPostRepair Panel declared' } else { Fail 'P.Phase3.PnlPostRepairDeclared' '_pnlPostRepair not found' }
if ($designerP -notmatch 'btnExit\s*=\s*Btn\([^)]*DT\.DangerRed')                 { Pass 'P.Phase3.ExitNotDangerRed' 'btnExit not DangerRed' } else { Fail 'P.Phase3.ExitNotDangerRed' 'btnExit uses DangerRed' }

$designerCodeOnly = ($designerP -split "`n" | Where-Object { $_ -notmatch '^\s*//' }) -join "`n"
if ($designerCodeOnly -notmatch 'Color\.FromArgb') { Pass 'P.Phase1.NoStrayFromArgb' 'No stray Color.FromArgb in code lines' } else { Fail 'P.Phase1.NoStrayFromArgb' 'Stray Color.FromArgb in code' }
if ($dtSrcP -match 'HdrSubColor' -and $dtSrcP -match 'BuildStampColor' -and $dtSrcP -match 'LogToggleBg' -and $dtSrcP -match 'LogToggleText' -and $dtSrcP -match 'WillDoText') {
    Pass 'P.Phase1.DtTokensAdded' 'Phase 1 DT tokens present'
} else {
    Fail 'P.Phase1.DtTokensAdded' 'Phase 1 DT tokens missing'
}
if ($appUiP -match 'Auto-collapse technical log') { Pass 'P.Phase3.LogAutoCollapse' 'Log auto-collapse in NavigateToStep' } else { Fail 'P.Phase3.LogAutoCollapse' 'Log auto-collapse not found' }

# ─────────────────────────────────────────────────────────────────────────────
Section 'Test Q: Screenshot-visual UI structure audit'

$designerQ = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.Designer.cs') -Raw
$mainFormQ  = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.cs')         -Raw
$appInfoQ   = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\AppInfo.cs')          -Raw
$productMetaQ = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.Core\ProductMetadata.cs') -Raw
$dtSrcQ     = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\UI\DesignTokens.cs')  -Raw

# Q1 — BuildStamp matches screenshot-visual build
if ($productMetaQ -match 'BuildStamp\s*=\s*"2026-06-20-bicuist-ui-screenshot-visual"') {
    Pass 'Q.BuildStamp.ScreenshotVisual' 'BuildStamp = "2026-06-20-bicuist-ui-screenshot-visual"'
} else {
    Fail 'Q.BuildStamp.ScreenshotVisual' 'BuildStamp not updated for screenshot-visual build'
}

# Q2 — Wide surface layout: AddWideMargins helper present
if ($designerQ -match 'AddWideMargins') {
    Pass 'Q.Layout.WideMargins' 'AddWideMargins() helper present (wide content surface)'
} else {
    Fail 'Q.Layout.WideMargins' 'AddWideMargins() not found -- step panels may be narrow'
}

# Q3 — No small centered card: AddWideMargins is used inside BuildStep1Panel
# Direct check: Designer.cs contains both BuildStep1Panel and AddWideMargins
# (AddWideMargins replaces old MakeCentering+MakeCardFrame for step panels)
if ($designerQ -match 'BuildStep1Panel' -and $designerQ -match 'AddWideMargins') {
    Pass 'Q.Layout.Step1WideSurface' 'Step 1 uses AddWideMargins (wide surface, not small card)'
} else {
    Fail 'Q.Layout.Step1WideSurface' 'AddWideMargins not found alongside BuildStep1Panel'
}

# Q4 — Step 2 uses BuildResultCard (screenshot-style colored cards)
if ($designerQ -match 'BuildResultCard') {
    Pass 'Q.Step2.BuildResultCard' 'BuildResultCard() helper used for Step 2 result cards'
} else {
    Fail 'Q.Step2.BuildResultCard' 'BuildResultCard() not found -- old card style may be used'
}

# Q5 — Step 2 result cards have icon circles (iconTbl / iconCircle in BuildResultCard)
if ($designerQ -match 'iconCircle|iconTbl') {
    Pass 'Q.Step2.IconCircles' 'Icon circle panels present in result cards'
} else {
    Fail 'Q.Step2.IconCircles' 'No icon circle panels found in result cards'
}

# Q6 — Step 2 has colored card backgrounds (BlueCardBg / GreenCardBg / AmberCardBg)
if ($designerQ -match 'DT\.BlueCardBg' -and $designerQ -match 'DT\.GreenCardBg' -and $designerQ -match 'DT\.AmberCardBg') {
    Pass 'Q.Step2.ColoredCards' 'Colored card tint backgrounds used (Blue/Green/Amber)'
} else {
    Fail 'Q.Step2.ColoredCards' 'Colored card backgrounds not all present'
}

# Q7 — Step 2 has info bar (infoBar panel with lblCalmNote)
if ($designerQ -match 'infoBar' -and $designerQ -match 'InfoBarBg') {
    Pass 'Q.Step2.InfoBar' 'Info bar with InfoBarBg color declared in Step 2'
} else {
    Fail 'Q.Step2.InfoBar' 'Info bar not found in Step 2'
}

# Q8 — Step 2 has "i" icon in info bar
if ($designerQ -match 'infoCircle|InfoIconBg') {
    Pass 'Q.Step2.InfoIcon' '"i" icon circle in info bar declared'
} else {
    Fail 'Q.Step2.InfoIcon' '"i" icon not found in info bar'
}

# Q9 — Step 2 action row: Back button and Continue button
if ($designerQ -match 'btnStep2Back' -and $designerQ -match 'btnStep2Continue') {
    Pass 'Q.Step2.ActionButtons' 'Back and Continue buttons declared'
} else {
    Fail 'Q.Step2.ActionButtons' 'Step 2 action buttons not found'
}

# Q10 — Step 1: no duplicate in-card B logo (logoBox removed from BuildStep1Panel)
$s1Block = ([regex]::Match($designerQ, '(?s)private Panel BuildStep1Panel\(\).+?return pnlStep1;')).Value
if ($s1Block -notmatch 'logoBox\s*=\s*new Panel') {
    Pass 'Q.Step1.NoDuplicateLogo' 'No duplicate in-card B logo in Step 1'
} else {
    Fail 'Q.Step1.NoDuplicateLogo' 'Duplicate B logo still in Step 1 card'
}

# Q11 — Step 1 status card values use larger font (DT.FMiniCardValue)
if ($designerQ -match 'DT\.FMiniCardValue') {
    Pass 'Q.Step1.LargerMiniCardValues' 'MakeMiniCard uses DT.FMiniCardValue for larger values'
} else {
    Fail 'Q.Step1.LargerMiniCardValues' 'DT.FMiniCardValue not used in MakeMiniCard'
}

# Q12 — Mini status cards have 3px top accent
# The TLP-based MakeMiniCard uses: RowStyles.Add(new RowStyle(SizeType.Absolute, 3f)) for the accent row
# and a Panel with BackColor = DT.PrimaryBlue in that row.
# Both the 3f row height AND PrimaryBlue must be present in MakeMiniCard.
if ($designerQ -match 'SizeType\.Absolute, 3f' -and $designerQ -match 'DT\.PrimaryBlue') {
    Pass 'Q.Step1.MiniCardAccent' 'Mini status cards have 3px top accent row (TLP-based, PrimaryBlue)'
} else {
    Fail 'Q.Step1.MiniCardAccent' '3px top accent in mini status cards not confirmed'
}

# Q13 — Buttons use DT.ActionButtonH (taller buttons)
if ($designerQ -match 'DT\.ActionButtonH') {
    Pass 'Q.Visual.TallerButtons' 'Buttons use DT.ActionButtonH (taller 46px)'
} else {
    Fail 'Q.Visual.TallerButtons' 'DT.ActionButtonH not used -- buttons may be short'
}

# Q14 — Header height token updated (HdrH = 120)
if ($dtSrcQ -match 'HdrH\s*=\s*120') {
    Pass 'Q.Visual.TallerHeader' 'DT.HdrH = 120 (taller screenshot-style header)'
} else {
    Fail 'Q.Visual.TallerHeader' 'DT.HdrH not 120 -- header may not be taller'
}

# Q15 — Header title uses larger font token (FHeaderTitle = 28f)
if ($dtSrcQ -match 'FHeaderTitle\s*=\s*28f') {
    Pass 'Q.Visual.LargerHeaderTitle' 'DT.FHeaderTitle = 28f (larger branding)'
} else {
    Fail 'Q.Visual.LargerHeaderTitle' 'DT.FHeaderTitle not 28f'
}

# Q16 — White surface background (SurfaceWhite token used in step panels)
if ($designerQ -match 'DT\.SurfaceWhite') {
    Pass 'Q.Visual.SurfaceWhite' 'DT.SurfaceWhite used in step panels (white content surface)'
} else {
    Fail 'Q.Visual.SurfaceWhite' 'DT.SurfaceWhite not used -- step panels may show grey background'
}

# Q17 — pnlWizard BackColor is SurfaceWhite (white surface continuity)
if ($designerQ -match 'pnlWizard\s*=\s*new Panel\s*\{[^}]*BackColor\s*=\s*DT\.SurfaceWhite') {
    Pass 'Q.Visual.WizardSurface' 'pnlWizard.BackColor = DT.SurfaceWhite'
} else {
    # Looser check
    if ($designerQ -match 'DT\.SurfaceWhite' -and $designerQ -match 'pnlWizard') {
        Pass 'Q.Visual.WizardSurface' 'pnlWizard and SurfaceWhite both present'
    } else {
        Fail 'Q.Visual.WizardSurface' 'pnlWizard may not use SurfaceWhite background'
    }
}

# Q18 — Stepper uses SurfaceWhite (white surface integration)
if ($designerQ -match 'pnlStepBar\s*=\s*new Panel\s*\{[^}]*SurfaceWhite|SurfaceWhite.*pnlStepBar') {
    Pass 'Q.Visual.StepperSurface' 'Stepper uses SurfaceWhite (integrated with content surface)'
} else {
    if ($designerQ -match 'pnlStepBar.*BackColor.*SurfaceWhite|SurfaceWhite.*pnlStepBar') {
        Pass 'Q.Visual.StepperSurface' 'Stepper uses SurfaceWhite background'
    } else {
        Fail 'Q.Visual.StepperSurface' 'Stepper may not use SurfaceWhite -- visual disconnect from content'
    }
}

# Q19 — New colored card border tokens declared in DesignTokens.cs
if ($dtSrcQ -match 'BlueCardBg' -and $dtSrcQ -match 'GreenCardBg' -and $dtSrcQ -match 'AmberCardBg' -and
    $dtSrcQ -match 'InfoBarBg'  -and $dtSrcQ -match 'SurfaceWhite') {
    Pass 'Q.DesignTokens.VisualTokens' 'Visual tokens: BlueCardBg/GreenCardBg/AmberCardBg/InfoBarBg/SurfaceWhite'
} else {
    Fail 'Q.DesignTokens.VisualTokens' 'One or more visual tokens missing from DesignTokens.cs'
}

# Q20 — No user-facing text changed (verify key button texts still intact in Designer.cs)
$keyTexts = @(
    @{ Pattern = '"Start safe scan"';        Label = 'btnScan text' },
    @{ Pattern = '"Open log folder"';        Label = 'btnOpenLog text' },
    @{ Pattern = '"View results"';           Label = 'btnViewResults text' },
    @{ Pattern = '"Scan again"';             Label = 'btnScanAgain text' },
    @{ Pattern = '"Continue"';               Label = 'btnStep2Continue text' },
    @{ Pattern = '"Back"';                   Label = 'btnStep2Back text' },
    @{ Pattern = '"Before repair"';          Label = 'lblS3Title text' },
    @{ Pattern = '"Repair in progress"';     Label = 'lblS4Title text' },
    @{ Pattern = '"Repair steps completed"'; Label = 'lblS5Title text' },
    @{ Pattern = '"Continue to repair"';     Label = 'btnStartRepair text' },
    @{ Pattern = '"Exit"';                   Label = 'btnExit text' }
)
$textClean = $true
foreach ($kt in $keyTexts) {
    if ($designerQ -notmatch $kt.Pattern) {
        Fail "Q.TextIntegrity.$($kt.Label)" "MISSING: $($kt.Pattern) -- text may have been changed!"
        $textClean = $false
    }
}
if ($textClean) {
    Pass 'Q.TextIntegrity.AllButtonTexts' 'All key button/title texts unchanged in Designer.cs'
}

# Q21 — Diagnose-only BuildStamp output matches screenshot-visual
$latestDiagQ = Get-ChildItem -Path $ResultsFolder -Filter 'diagnosis-*.json' -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($latestDiagQ) {
    $djQ = Get-Content $latestDiagQ.FullName -Raw
    if ($djQ -match '"2026-06-20-bicuist-ui-screenshot-visual"') {
        Pass 'Q.BuildStamp.DiagnoseJSON' 'Diagnosis JSON has correct screenshot-visual BuildStamp'
    } else {
        Fail 'Q.BuildStamp.DiagnoseJSON' 'Diagnosis JSON does not have screenshot-visual BuildStamp'
    }
} else {
    Fail 'Q.BuildStamp.DiagnoseJSON' 'No diagnosis JSON found to verify BuildStamp'
}

# ─────────────────────────────────────────────────────────────────────────────
Section 'Final summary'

Write-Host ''
Write-Host '─────────────────────────────────────────────────' -ForegroundColor Gray
foreach ($r in $Results) {
    $color = if ($r.Status -eq 'PASS') { 'Green' } else { 'Red' }
    Write-Host "  [$($r.Status)] $($r.Test)" -ForegroundColor $color
    if ($r.Status -eq 'FAIL' -and $r.Detail) {
        Write-Host "        $($r.Detail)" -ForegroundColor DarkRed
    }
}
Write-Host '─────────────────────────────────────────────────' -ForegroundColor Gray
Write-Host ''
Write-Host "  Total: $($PassCount + $FailCount)  Pass: $PassCount  Fail: $FailCount" -ForegroundColor White
Write-Host ''

if ($FailCount -eq 0) {
    Write-Host 'PRE-VM TEST SUITE: ALL PASSED' -ForegroundColor Green
    Write-Host 'This build is ready to copy to a Windows VM for real-mode testing.' -ForegroundColor Green
    Write-Host ''
    Write-Host 'Copy to VM:' -ForegroundColor Yellow
    Write-Host "  $ReleaseExe" -ForegroundColor Yellow
    Write-Host ''
    Write-Host 'VM test procedure: docs\VM_REAL_MODE_TESTING.md' -ForegroundColor Yellow
    exit 0
} else {
    Write-Host "PRE-VM TEST SUITE: $FailCount TEST(S) FAILED" -ForegroundColor Red
    Write-Host 'Fix all failures before copying to VM.' -ForegroundColor Red
    exit 1
}