#Requires -Version 5.1
# Full end-to-end verification: build, tests, server activation, licence crypto,
# published payload, and UI wiring. Exit 0 only when everything passes.
# Run: powershell -ExecutionPolicy Bypass -File scripts\run-e2e-verification.ps1

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ProjectRoot   = Split-Path -Parent $PSScriptRoot
$ReleaseExe    = Join-Path $ProjectRoot 'release\CleanupTool.exe'
$PayloadDir    = Join-Path $ProjectRoot 'release\payload'
$PayloadZip    = Join-Path $ProjectRoot 'web\public\download\payload.zip'
$PayloadVer    = Join-Path $ProjectRoot 'web\public\download\payload.version'
$ServerBase    = 'https://bicuist.com'
$PassCount     = 0
$FailCount     = 0
$Results       = [System.Collections.Generic.List[object]]::new()

function Pass([string]$id, [string]$detail) {
    $script:PassCount++
    $script:Results.Add([PSCustomObject]@{ Id = $id; Status = 'PASS'; Detail = $detail })
    Write-Host "  [PASS] $id" -ForegroundColor Green
    if ($detail) { Write-Host "         $detail" -ForegroundColor DarkGreen }
}

function Fail([string]$id, [string]$detail) {
    $script:FailCount++
    $script:Results.Add([PSCustomObject]@{ Id = $id; Status = 'FAIL'; Detail = $detail })
    Write-Host "  [FAIL] $id" -ForegroundColor Red
    if ($detail) { Write-Host "         $detail" -ForegroundColor DarkRed }
}

function Section([string]$title) {
    Write-Host ''
    Write-Host "=== $title ===" -ForegroundColor Cyan
}

Write-Host ''
Write-Host '========================================================' -ForegroundColor Cyan
Write-Host '  Bicuist - Full E2E Verification' -ForegroundColor Cyan
Write-Host '========================================================' -ForegroundColor Cyan
Write-Host "  Time: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Host ''

# ── 1. Build + unit/integration tests ───────────────────────────────────────
Section '1. Build and automated tests'

dotnet build (Join-Path $ProjectRoot 'CleanupTool.sln') -c Release 2>&1 | Out-Null
if ($LASTEXITCODE -eq 0) { Pass '1.1.Build' 'Release build succeeded' } else { Fail '1.1.Build' "dotnet build exit $LASTEXITCODE" }

$testOut = dotnet test (Join-Path $ProjectRoot 'CleanupTool.sln') -c Release --no-build 2>&1 | Out-String
if ($testOut -match 'Failed:\s+0') { Pass '1.2.UnitIntegration' 'All dotnet tests passed' }
else { Fail '1.2.UnitIntegration' ($testOut -split "`n" | Select-Object -Last 6) -join ' ' }

$prevEap = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
$preVmOut = & powershell -ExecutionPolicy Bypass -File (Join-Path $ProjectRoot 'scripts\run-pre-vm-tests.ps1') 2>&1 | Out-String
$preVmExit = $LASTEXITCODE
$ErrorActionPreference = $prevEap
if ($preVmExit -eq 0) { Pass '1.3.PreVmSuite' 'Pre-VM suite passed' }
else {
    $failedLines = ($preVmOut -split "`n") | Where-Object { $_ -match '\[FAIL\]' } | Select-Object -First 8
    Fail '1.3.PreVmSuite' (($failedLines -join '; ') -replace '\s+', ' ')
}

# ── 2. UI button wiring (critical path) ─────────────────────────────────────
Section '2. UI click-handler wiring'

$designer = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.Designer.cs') -Raw
$mainForm = Get-Content (Join-Path $ProjectRoot 'src\CleanupTool.App\MainForm.cs') -Raw

$wiring = @(
    @{ Btn = 'btnScan';        Handler = 'btnScan_Click' },
    @{ Btn = 'btnScanAgain';   Handler = 'btnScanAgain_Click' },
    @{ Btn = 'btnViewResults'; Handler = 'btnViewResults_Click' },
    @{ Btn = 'btnOpenLog';     Handler = 'btnOpenLog_Click' },
    @{ Btn = 'btnStartRepair'; Handler = 'btnStartRepair_Click' },
    @{ Btn = 'btnCancelRepair';Handler = 'btnCancelRepair_Click' },
    @{ Btn = 'btnExit';        Handler = 'btnExit_Click' }
)

foreach ($w in $wiring) {
    $pat = "$($w.Btn)\.Click\s*\+=\s*$($w.Handler)"
    if ($designer -match $pat -and $mainForm -match "void $($w.Handler)") {
        Pass "2.Wire.$($w.Btn)" "$($w.Btn) -> $($w.Handler)"
    } else {
        Fail "2.Wire.$($w.Btn)" "Missing wiring: $pat"
    }
}

# ── 3. Published artefacts ────────────────────────────────────────────────────
Section '3. Published EXE and payload'

if (Test-Path $ReleaseExe) { Pass '3.1.BootstrapExe' $ReleaseExe }
else { Fail '3.1.BootstrapExe' 'release\CleanupTool.exe missing - run publish-release.ps1' }

if (Test-Path $PayloadZip) {
    $mb = [math]::Round((Get-Item $PayloadZip).Length / 1MB, 1)
    if ($mb -gt 50) { Pass '3.2.PayloadZip' "$mb MB" } else { Fail '3.2.PayloadZip' "Too small: $mb MB" }
} else { Fail '3.2.PayloadZip' 'payload.zip missing' }

$localVer = if (Test-Path $PayloadVer) { (Get-Content $PayloadVer -Raw).Trim() } else { '' }
if ($localVer.Length -eq 64) { Pass '3.3.LocalPayloadVersion' $localVer }
else { Fail '3.3.LocalPayloadVersion' 'Invalid or missing payload.version' }

$installedExe = Join-Path $env:LOCALAPPDATA 'Programs\Bicuist\CleanupTool.exe'
if (Test-Path $installedExe) {
    $instVerPath = Join-Path (Split-Path $installedExe) 'version.txt'
    $instVer = if (Test-Path $instVerPath) { (Get-Content $instVerPath -Raw).Trim() } else { '(none)' }
    if ($instVer -eq $localVer) { Pass '3.4.LocalInstallVersion' "Matches publish: $instVer" }
    else { Fail '3.4.LocalInstallVersion' "installed=$instVer published=$localVer" }
} else {
    Fail '3.4.LocalInstallVersion' 'No local install at %LocalAppData%\Programs\Bicuist'
}

# ── 4. Live server ────────────────────────────────────────────────────────────
Section '4. Live server (bicuist.com)'

try {
    $health = Invoke-RestMethod -Uri "$ServerBase/health" -TimeoutSec 20
    if ($health.ok -eq $true) { Pass '4.1.Health' 'ok=true' }
    else { Fail '4.1.Health' ($health | ConvertTo-Json -Compress) }
} catch {
    Fail '4.1.Health' $_.Exception.Message
}

try {
    $remoteVer = (Invoke-WebRequest -Uri "$ServerBase/download/payload.version" -UseBasicParsing -TimeoutSec 20).Content.Trim()
    if ($remoteVer -eq $localVer) { Pass '4.2.RemotePayloadVersion' "Matches local: $remoteVer" }
    else { Fail '4.2.RemotePayloadVersion' "remote=$remoteVer local=$localVer" }
} catch {
    Fail '4.2.RemotePayloadVersion' $_.Exception.Message
}

# ── 5. Activation + licence signing (live server round-trip) ─────────────────
Section '5. Activation and licence verification'

$testProj = Join-Path $ProjectRoot 'tests\CleanupTool.Tests.Unit\CleanupTool.Tests.Unit.csproj'
$pcIdFile = Join-Path $env:TEMP "bicuist-e2e-pcid.txt"
Remove-Item $pcIdFile -Force -ErrorAction SilentlyContinue
$env:BICUIST_E2E_PCID_FILE = $pcIdFile
dotnet test $testProj -c Release --no-build --filter "E2e_export_pc_id" 2>&1 | Out-Null
$env:BICUIST_E2E_PCID_FILE = $null

if (-not (Test-Path $pcIdFile)) { Fail '5.0.LocalPcId' 'Could not export machine pcId' }
else {
    $testPcId = (Get-Content $pcIdFile -Raw).Trim()
    Pass '5.0.LocalPcId' $testPcId
}

$sessionId = $null

try {
    $startBody = @{ pcId = $testPcId } | ConvertTo-Json
    $start = Invoke-RestMethod -Method Post -Uri "$ServerBase/session/start" `
        -ContentType 'application/json' -Body $startBody -TimeoutSec 20
    $sessionId = $start.sessionId
    if ($sessionId) { Pass '5.1.SessionStart' "sessionId=$sessionId pcId=$testPcId" }
    else { Fail '5.1.SessionStart' 'No sessionId returned' }
} catch {
    Fail '5.1.SessionStart' $_.Exception.Message
}

if ($sessionId) {
    try {
        $headers = @{ 'User-Agent' = 'Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36' }
        $begin = Invoke-RestMethod -Method Post -Uri "$ServerBase/api/session/$sessionId/begin" `
            -Headers $headers -TimeoutSec 45
        if ($begin.status -eq 'confirmed') { Pass '5.2.GraceActivate' 'Phone begin returned confirmed' }
        else { Fail '5.2.GraceActivate' ($begin | ConvertTo-Json -Compress) }
    } catch {
        Fail '5.2.GraceActivate' $_.Exception.Message
    }

    try {
        $status = Invoke-RestMethod -Uri "$ServerBase/api/session/$sessionId/status" -TimeoutSec 20
        if ($status.status -eq 'confirmed' -and $status.licenseToken -and $status.sig -and $status.activatedAt) {
            Pass '5.3.StatusHasLicence' 'licenseToken + sig + activatedAt present'
        } else {
            Fail '5.3.StatusHasLicence' ($status | ConvertTo-Json -Compress)
        }

        # Verify signature with Node (same as server) + dotnet test helper
        $licJson = @{
            pcId        = $testPcId
            activated   = $true
            activatedAt = $status.activatedAt
            token       = $status.licenseToken
            sig         = $status.sig
        } | ConvertTo-Json
        $licFile = Join-Path $env:TEMP "bicuist-e2e-lic-$sessionId.json"
        [System.IO.File]::WriteAllText($licFile, $licJson)

        $nodeScript = Join-Path $ProjectRoot 'web\scripts\verify-licence-file.mjs'
        if (-not (Test-Path $nodeScript)) {
            Fail '5.4.NodeSigVerify' 'verify-licence-file.mjs missing'
        } else {
            try {
                $nodeOut = node $nodeScript $licFile 2>&1 | Out-String
                if ($nodeOut -match 'NODE_VERIFY=ok') { Pass '5.4.NodeSigVerify' 'Server signature valid' }
                else { Fail '5.4.NodeSigVerify' $nodeOut.Trim() }
            } catch {
                Fail '5.4.NodeSigVerify' $_.Exception.Message
            }
        }

        try {
            $env:BICUIST_E2E = '1'
            $env:BICUIST_E2E_LIC_PATH = $licFile
            $e2eTest = dotnet test $testProj -c Release --no-build --filter "E2e_live_server_licence" 2>&1 | Out-String
            if ($e2eTest -match 'Passed!') { Pass '5.5.CSharpLicenceVerify' 'LicenseService accepts live server licence' }
            else { Fail '5.5.CSharpLicenceVerify' ($e2eTest -split "`n" | Select-Object -Last 8) -join ' ' }
        } catch {
            Fail '5.5.CSharpLicenceVerify' $_.Exception.Message
        } finally {
            $env:BICUIST_E2E = $null
            $env:BICUIST_E2E_LIC_PATH = $null
            Remove-Item $licFile -Force -ErrorAction SilentlyContinue
        }
    } catch {
        Fail '5.3.StatusBlock' $_.Exception.Message
    }
}

# ── 6. Website download safe test (real user path on this PC) ────────────────
Section '6. Website download safe test (your PC)'

$prevEap = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
$websiteOut = & powershell -ExecutionPolicy Bypass -File (Join-Path $ProjectRoot 'scripts\run-website-safe-test.ps1') 2>&1 | Out-String
$websiteExit = $LASTEXITCODE
$ErrorActionPreference = $prevEap

if ($websiteExit -eq 0) { Pass '6.WebsiteSafeTest' 'Downloaded from bicuist.com; diagnose-only + dry-run passed' }
else {
    $failedLines = ($websiteOut -split "`n") | Where-Object { $_ -match '\[FAIL\]' } | Select-Object -First 6
    Fail '6.WebsiteSafeTest' (($failedLines -join '; ') -replace '\s+', ' ')
}

# ── 7. Local licence persistence (this machine) ───────────────────────────────
Section '7. Local licence persistence'

$licLegacy = Join-Path $env:ProgramData 'Bicuist\license.json'
$licLocal  = Join-Path $env:LOCALAPPDATA 'Bicuist\license.json'
$realLicTest = dotnet test $testProj -c Release --no-build --filter "real_programdata" 2>&1 | Out-String
if ($realLicTest -match 'Passed!') { Pass '7.1.ProgramDataLicence' 'Existing licence verifies on this PC' }
elseif (-not (Test-Path $licLegacy) -and -not (Test-Path $licLocal)) {
    Fail '7.1.ProgramDataLicence' 'No licence file found - run activation once in section 5 first'
} else { Fail '7.1.ProgramDataLicence' 'Licence on disk failed verification' }

# ── Summary ───────────────────────────────────────────────────────────────────
Section 'E2E Summary'

Write-Host ''
foreach ($r in $Results) {
    $color = if ($r.Status -eq 'PASS') { 'Green' } else { 'Red' }
    Write-Host "  [$($r.Status)] $($r.Id)" -ForegroundColor $color
    if ($r.Status -eq 'FAIL' -and $r.Detail) { Write-Host "           $($r.Detail)" -ForegroundColor DarkRed }
}
Write-Host ''
Write-Host "  Total: $($PassCount + $FailCount)  Pass: $PassCount  Fail: $FailCount" -ForegroundColor White
Write-Host ''

if ($FailCount -eq 0) {
    Write-Host 'E2E VERIFICATION: ALL PASSED' -ForegroundColor Green
    exit 0
}
Write-Host "E2E VERIFICATION: $FailCount FAILURE(S) - DO NOT SHIP" -ForegroundColor Red
exit 1
