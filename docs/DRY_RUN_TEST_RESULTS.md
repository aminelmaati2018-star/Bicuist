# Cleanup Tool — Dry-Run Test Results

**Version:** 0.1.0  
**SDK:** .NET 8.0.422  
**Framework:** net8.0-windows

---

## Test environment

| Field | Value |
|-------|-------|
| Date/time | ___________________________ |
| Windows version | ___________________________ |
| OS build | ___________________________ |
| .NET SDK version | 8.0.422 |
| Running as admin | Yes / No |
| Dry-run mode enabled | Yes |

---

## Automated headless dry-run result (hardened — final)

**Status: COMPLETED AND PASSED**

**Run date:** 2026-06-17  
**Command:** `.\scripts\run-headless-dryrun-test.ps1`

| Field | Value |
|-------|-------|
| Result JSON | `C:\ProgramData\CleanupTool\TestResults\dry-run-result-20260617-021806.json` |
| Log file | `C:\ProgramData\CleanupTool\Logs\cleanup-2026-06-17_02-18-06_dryrun.log` |
| Log file exists | True |
| App version | 0.1.0 |
| Windows version | Windows 10 Pro 22H2 |
| OS build | 19045.6466 |
| Architecture | X64 |
| Admin | No (not required for dry-run) |
| Scan completed | True |
| Repair engine ran | True |
| Repair outcome | Success |

**[A] Simulation coverage — all must be TRUE:**

| Step flag | Result |
|-----------|--------|
| restorePointStepReached | true [OK] |
| stopServicesStepReached | true [OK] |
| clearUpdateStateStepReached | true [OK] |
| bitsResetStepReached | true [OK] |
| restartServicesStepReached | true [OK] |
| dismStepReached | true [OK] |
| sfcStepReached | true [OK] |
| logGenerationStepReached | true [OK] |

**[B] Real-action safety — all must be FALSE:**

| Safety flag | Result |
|-------------|--------|
| servicesStopped | false [OK] |
| foldersRenamed | false [OK] |
| restorePointCreated | false [OK] |
| dismExecuted | false [OK] |
| sfcExecuted | false [OK] |
| bitsResetExecuted | false [OK] |
| realSystemChanges | false [OK] |

**passed: true — errors: []**

**Bugs fixed during development of this test:**

1. **RepairEngine early-exit bug:** `RepairResult.Outcome` was initialized to `RepairOutcome.Cancelled`. The guard `if (result.Outcome == RepairOutcome.Cancelled)` fired on every run, stopping the engine after the restore point step. Fixed using a local `bool userCancelledRepair` flag. This bug was caught by adding step coverage tracking — without it, the test would have passed incorrectly.

2. **Empty logFilePath:** `HeadlessDryRunRunner` was not calling `log.BeginSession(isDryRun: true)`, so `LogFilePath` was always empty. Fixed by calling `BeginSession` before any logging in the headless runner.

---

## Manual dry-run test (optional for now)

The automated headless test above covers all safety checks. Manual UI dry-run testing is still useful for verifying the UI experience but is not required before VM real-mode testing.

To run manually:

```powershell
dotnet run --project C:\Users\amine\Desktop\CleanupTool\src\CleanupTool.App\CleanupTool.App.csproj
```

---

## Test checklist

### T-DRY-01: App opens
- [ ] App window opened without error
- [ ] Title shows "Cleanup Tool"
- [ ] Subtitle shows "Windows Update Loop Recovery Utility"
- Notes: ___________

### T-DRY-02: Admin status detection
- [ ] "Admin status" field in System Summary shows correct value
  - If running normally: shows "Not running as administrator" or similar
  - If running as admin: shows "Running as administrator"
- [ ] "Start repair" button is disabled (if not admin)
- [ ] Admin warning message is visible (if not admin)
- Notes: ___________

### T-DRY-03: Scan system
- [ ] Click "Scan system" button
- [ ] System summary panel populates (Windows version, OS build, architecture, boot time, disk space)
- [ ] Windows Update service status appears
- [ ] Detected issue panel shows a state (not blank)
- [ ] No errors or crashes
- Notes: ___________

### T-DRY-04: Dry-run checkbox
- [ ] "Dry run only" checkbox is visible
- [ ] Checkbox can be checked and unchecked
- Notes: ___________

### T-DRY-05: Start repair in dry-run mode
- [ ] Enable "Dry run only" checkbox
- [ ] Click "Start repair"
- [ ] Confirmation dialog appears with correct safety text
- [ ] Click "Continue"
- [ ] Repair checklist steps appear and progress
- Notes: ___________

### T-DRY-06: Dry-run does NOT stop services
- [ ] After dry-run completes, open services.msc
- [ ] wuauserv (Windows Update) status is UNCHANGED from before
- [ ] bits status is UNCHANGED from before
- [ ] cryptsvc status is UNCHANGED from before
- Result: Pass / Fail
- Notes: ___________

### T-DRY-07: Dry-run does NOT rename folders
- [ ] After dry-run completes, open C:\Windows\
- [ ] NO folder named "SoftwareDistribution.old-cleanup-tool-*" exists
- [ ] Open C:\Windows\System32\
- [ ] NO folder named "catroot2.old-cleanup-tool-*" exists
- Result: Pass / Fail
- Notes: ___________

### T-DRY-08: Dry-run does NOT run DISM/SFC
- [ ] Check log panel — DISM step shows "[DRY RUN] Would run: DISM.exe /Online /Cleanup-Image /RestoreHealth"
- [ ] Check log panel — SFC step shows "[DRY RUN] Would run: sfc /scannow"
- [ ] No DISM or SFC process appears in Task Manager during dry-run
- Result: Pass / Fail
- Notes: ___________

### T-DRY-09: Dry-run does NOT create restore point
- [ ] Check log — restore point step shows "[DRY RUN]" prefix
- [ ] Open System Properties → System Protection → System Restore
- [ ] No new restore point named "Cleanup Tool Restore Point" was created
- Result: Pass / Fail
- Notes: ___________

### T-DRY-10: Log panel shows simulated steps
- [ ] Log panel in UI shows output during dry-run
- [ ] All logged actions have "[DRY RUN]" prefix
- [ ] Log panel shows what would happen (not errors)
- Result: Pass / Fail
- Notes: ___________

### T-DRY-11: Log file created
- [ ] After dry-run, check: C:\ProgramData\CleanupTool\Logs\
- [ ] A file named cleanup-[timestamp].log exists
- [ ] Open file in Notepad — contains dry-run log entries
- [ ] Log contains "[DRY RUN]" markers
- [ ] Log contains start time, Windows version, admin status
- Log file path: ___________
- Result: Pass / Fail
- Notes: ___________

### T-DRY-12: Open log folder button
- [ ] Click "Open log folder" button
- [ ] File Explorer opens to C:\ProgramData\CleanupTool\Logs\
- Result: Pass / Fail
- Notes: ___________

### T-DRY-13: Exit button
- [ ] Click "Exit" button
- [ ] App closes cleanly
- Result: Pass / Fail
- Notes: ___________

---

## Issues found

List any unexpected behavior, errors, or UI problems:

1. ___________
2. ___________
3. ___________

---

## Pass/fail summary

| Test | Result |
|------|--------|
| T-DRY-01: App opens | Pass / Fail |
| T-DRY-02: Admin detection | Pass / Fail |
| T-DRY-03: Scan system | Pass / Fail |
| T-DRY-04: Dry-run checkbox | Pass / Fail |
| T-DRY-05: Start repair dialog | Pass / Fail |
| T-DRY-06: Services unchanged | Pass / Fail |
| T-DRY-07: No folders renamed | Pass / Fail |
| T-DRY-08: No DISM/SFC | Pass / Fail |
| T-DRY-09: No restore point | Pass / Fail |
| T-DRY-10: Log panel shows steps | Pass / Fail |
| T-DRY-11: Log file created | Pass / Fail |
| T-DRY-12: Open log folder | Pass / Fail |
| T-DRY-13: Exit | Pass / Fail |

**Overall dry-run result:** Pass / Fail / Partial

---

## Ready for VM real-mode testing?

- [ ] All dry-run tests passed
- [ ] No system changes were made by dry-run
- [ ] Log file confirmed clean
- [ ] Ready to move to Windows VM snapshot for real-mode testing

---

## Notes

_Add any additional observations here._