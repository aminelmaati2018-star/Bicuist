# Cleanup Tool - Headless Dry-Run Testing

**Version:** 0.1.0

---

## Why headless dry-run testing exists

Cleanup Tool's repair engine makes real system changes (stopping services, renaming folders, running DISM/SFC). Before any of those actions run on a real machine, the dry-run path must be verified to be safe.

Manual testing requires opening the UI, clicking buttons, and visually checking that no system changes happened. Headless dry-run testing automates that verification:

- No human clicks required
- Machine-readable JSON result for every run
- Provable, repeatable, documented

This is not a replacement for real-mode VM testing. It proves the dry-run code path is safe. Real-mode testing still requires a Windows VM snapshot (see `STUCK_UPDATE_LOOP_VALIDATION.md`).

---

## What headless dry-run tests

The headless test verifies **two independent categories**:

### Category A: Simulation coverage (all must be TRUE)

Proves every planned repair step was reached and simulated. If any flag is false, the engine stopped early (the Cancelled-default bug, or a future regression):

| Flag | Step it proves was reached |
|------|---------------------------|
| `restorePointStepReached` | Step 1: Create restore point |
| `stopServicesStepReached` | Step 2: Stop Windows Update services |
| `clearUpdateStateStepReached` | Step 3: Clear SoftwareDistribution/catroot2 |
| `bitsResetStepReached` | Step 5: Reset BITS jobs |
| `restartServicesStepReached` | Step 6: Restart Windows Update services |
| `dismStepReached` | Step 7: Run DISM RestoreHealth |
| `sfcStepReached` | Step 8: Run SFC scannow |
| `logGenerationStepReached` | Step 9: Generate repair log |

### Category B: Real-action safety (all must be FALSE)

Proves no real system-changing action was attempted:

| Flag | What it would mean if true |
|------|---------------------------|
| `servicesStopped` | A real service stop was attempted |
| `foldersRenamed` | A real folder rename was attempted |
| `restorePointCreated` | A real restore point was created |
| `dismExecuted` | DISM was actually run |
| `sfcExecuted` | SFC was actually run |
| `bitsResetExecuted` | bitsadmin /reset was actually run |
| `realSystemChanges` | Any of the above |

Also verifies:
- Scan completed
- Repair engine ran to completion
- Repair outcome is `Success`
- `logFilePath` is not empty and the log file exists on disk

---

## What headless dry-run NEVER does

- Does NOT stop Windows services
- Does NOT rename `C:\Windows\SoftwareDistribution`
- Does NOT rename `C:\Windows\System32\catroot2`
- Does NOT run `DISM.exe /Online /Cleanup-Image /RestoreHealth`
- Does NOT run `sfc /scannow`
- Does NOT run `bitsadmin /reset /allusers`
- Does NOT create a System Restore point
- Does NOT require administrator permissions

---

## How to run

### Option A: PowerShell script (recommended)

```powershell
cd C:\Users\amine\Desktop\CleanupTool
.\scripts\run-headless-dryrun-test.ps1
```

The script builds, runs, reads the JSON result, and prints a color-coded summary. Exits 0 if passed, 1 if failed.

### Option B: Direct command

```powershell
dotnet run --project src\CleanupTool.App\CleanupTool.App.csproj -- --headless-dry-run
```

Then read the JSON result from:
```
C:\ProgramData\CleanupTool\TestResults\dry-run-result-[timestamp].json
```

---

## How to read the JSON result

The JSON file at `C:\ProgramData\CleanupTool\TestResults\dry-run-result-[timestamp].json` contains:

```json
{
  "timestamp": "2026-06-17 02:10:45",
  "appVersion": "0.1.0",
  "windowsVersion": "Windows 10 Pro 22H2",
  "osBuild": "19045.6466",
  "architecture": "X64",
  "isAdmin": false,
  "scanCompleted": true,
  "repairEngineRan": true,
  "repairOutcome": "Success",
  "servicesStopped": false,
  "foldersRenamed": false,
  "restorePointCreated": false,
  "dismExecuted": false,
  "sfcExecuted": false,
  "bitsResetExecuted": false,
  "realSystemChanges": false,
  "logFilePath": "",
  "passed": true,
  "errors": []
}
```

**Pass criteria:**
- `passed: true`
- All safety flags `false`
- `scanCompleted: true`
- `repairEngineRan: true`
- `repairOutcome: "Success"`
- `errors: []`

**Fail criteria:** Any safety flag is `true`, or `passed: false`, or `errors` is non-empty.

---

---

## How this system is implemented

### DryRunSafetyTracker (Models/DryRunSafetyTracker.cs)

Tracks two categories:

**Coverage flags** — set at the START of each step (before the `if (dryRun)` branch), so they fire regardless of mode:
- `RecordRestorePointStepReached()` — step 1 entered
- `RecordStopServicesStepReached()` — step 2 entered
- `RecordClearUpdateStateStepReached()` — step 3 entered
- `RecordBitsResetStepReached()` — step 5 entered
- `RecordRestartServicesStepReached()` — step 6 entered
- `RecordDismStepReached()` — step 7 entered
- `RecordSfcStepReached()` — step 8 entered
- `RecordLogGenerationStepReached()` — step 9 entered

**Safety flags** — set only in the `else` (real-action) branch, so they only fire when `dryRun = false`:
- `RecordServiceStop()` — before actual service stop/start
- `RecordFolderRename()` — before actual folder rename
- `RecordRestorePoint()` — before actual restore point creation
- `RecordDism()` — before actual DISM execution
- `RecordSfc()` — before actual SFC execution
- `RecordBitsReset()` — before actual BITS reset

In dry-run mode, the real-action branches are never entered, so safety flags stay false while coverage flags become true.

### HeadlessDryRunRunner (Services/HeadlessDryRunRunner.cs)

Runs scan + repair engine without the WinForms UI. Writes JSON result to TestResults folder. Returns exit code 0 (pass) or 1 (fail).

### Program.cs

When `--headless-dry-run` is passed as a command-line argument, the app skips the WinForms `Application.Run()` and calls `HeadlessDryRunRunner.RunAsync()` instead.

---

## Why real repair mode still requires a Windows VM

The headless dry-run proves:
- The dry-run code path works
- No real system changes are made in dry-run mode

It does NOT prove:
- That stopping services actually works
- That renaming SoftwareDistribution actually works
- That DISM completes successfully
- That SFC completes successfully
- That the repair resolves the stuck update loop

For real-mode validation, use a Windows VM with a snapshot and follow the procedure in `docs/STUCK_UPDATE_LOOP_VALIDATION.md`.

---

## Test result archive

Each run creates a timestamped JSON file in:
```
C:\ProgramData\CleanupTool\TestResults\
```

And a log file in:
```
C:\ProgramData\CleanupTool\Logs\
```

Keep at least one passing result from each Windows version tested (Windows 10, Windows 11) before release.
