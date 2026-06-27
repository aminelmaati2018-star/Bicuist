# Cleanup Tool — Stuck Update Loop Validation

**Version:** 0.1.0  
**Purpose:** Prove that Cleanup Tool actually targets and resolves the real "stuck Working on updates" problem.

This document describes the exact validation process required before making any claim that Cleanup Tool resolves Windows Update loop issues. We only claim what the test proves.

---

## Validation levels

There are two validation levels. Both are required before release.

### Level 1 — Real repair path works safely in a normal VM

**What it proves:**
- The repair engine runs to completion without crashing
- All 8 repair steps are actually attempted (not skipped)
- Services are stopped, folders renamed, DISM runs, SFC runs, services restart
- A log file is created with complete output
- The system is in a clean state after repair

**How to run Level 1:**
See `docs/VM_REAL_MODE_TESTING.md` — use the `scripts/run-vm-real-test.ps1` script inside a Windows VM with a snapshot.

**Pass criteria for Level 1:**
- `vm-real-result-[timestamp].json` shows `passed: true`
- All 8 step-attempted flags are `true`
- `softwareDistributionBackupExists: true` in after snapshot
- `catroot2BackupExists: true` in after snapshot
- `wuauservStatus: Running` in after snapshot
- Log file exists and contains DISM + SFC output

**Level 1 does NOT prove:** That the tool fixes a stuck update loop.  
**Level 1 only proves:** That the repair engine runs correctly and makes the expected system changes.

---

### Level 2 — Real repair path clears a stuck/interrupted Windows Update state

**What it proves:**
- Starting from a state with Windows Update symptoms (failed/stuck/pending update)
- After running Cleanup Tool and restarting, Windows Update can check again normally
- The tool cleared the broken update state

**How to run Level 2:**
Use the procedures in the **Validation Methods** section of this document (Method A or Method B).

**Evidence required for Level 2:**

Before repair:
- [ ] Screenshot or description of stuck/pending update symptoms
- [ ] `beforeSnapshot` from the JSON result (service statuses, pending reboot indicators)
- [ ] Log file from the repair run

After repair and restart:
- [ ] `afterSnapshot` from the JSON result
- [ ] Windows Update screen screenshot showing a different/clear state (not the same stuck state)
- [ ] Description: did the PC boot to the desktop? Did Windows Update run normally?

**Only after Level 2 passes** can any claim be made that the tool resolves stuck update loops.

**Level 2 status: PENDING — requires VM.**

---

## The problem this tool targets

A user's PC gets stuck on the **"Working on updates"** screen — at 70%, 100%, or another frozen percentage. The user performs a forced restart (e.g., holding the power button). Windows returns to the desktop.

After returning to the desktop, the PC is in a **broken Windows Update state**:
- The pending update is incomplete
- The SoftwareDistribution cache may hold a partial or corrupted download
- Windows Update services may have a broken pending state
- The PC may reboot into the same update screen again on next restart
- Windows Update may fail, freeze, or loop on the next check

**Cleanup Tool's claim:** It clears the broken pending update state and resets Windows Update components so that Windows Update can start fresh.

**This validation proves or disproves that claim with real test data.**

---

## Validation environment

- **Platform:** Windows 10 (21H2 or later) or Windows 11 (22H2 or later) VM
- **Hypervisor:** VMware Workstation, VirtualBox, Hyper-V, or similar
- **Requirements:** Snapshot capability, internet access in the VM, at least 40 GB disk
- **Defender:** Keep enabled throughout — do not disable

---

## Step-by-step validation procedure

### Phase 1: Prepare the VM

1. Install a clean Windows 10 or 11 VM
2. Let Windows Update run and apply all available updates
3. Take a snapshot: `Clean-Baseline`
4. Note the current Windows version and build:
   - Settings → System → About → OS build: `___________`

---

### Phase 2: Create a stuck update state

The goal is to simulate what happens when the "Working on updates" screen is interrupted. There are two methods:

#### Method A — Natural interruption (preferred for validation)
1. In the VM, trigger a Windows Update that requires a restart
2. Let the update begin applying (shows "Working on updates" screen)
3. While still on the update screen, hard-reset the VM (power off from hypervisor)
4. Boot the VM — Windows returns to the desktop
5. Take a snapshot: `After-Interrupted-Update`

#### Method B — Simulated state (for testing when a real update is not available)
1. Start with the clean baseline VM
2. Open PowerShell as administrator and run:
   ```powershell
   # Set the RebootRequired registry key (simulates a pending Windows Update reboot state)
   reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired" /f
   ```
3. Optionally add a fake pending file rename:
   ```powershell
   Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager" `
     -Name "PendingFileRenameOperations" `
     -Value @("\\??\\C:\\Windows\\Test.old", "")
   ```
4. Take a snapshot: `Simulated-Pending-State`

> **Note:** Method A is the real-world validation. Method B is a functional test only. Claims about fixing real interrupted updates must be backed by Method A results.

---

### Phase 3: Record before-repair state

Before running Cleanup Tool, document the current state:

**Screenshot checklist:**
- [ ] Screenshot: Windows Update (Settings → Windows Update) — shows state before repair
- [ ] Screenshot: `C:\Windows\` folder — shows SoftwareDistribution folder exists
- [ ] Screenshot: `C:\Windows\System32\` — shows catroot2 folder exists
- [ ] Screenshot: `services.msc` — shows Windows Update service state
- [ ] Screenshot: Registry Editor showing `RebootRequired` or `RebootPending` key (if present)

**Record:**

| Indicator | Before repair | Source |
|-----------|---------------|--------|
| RebootRequired key exists | Yes / No | Registry |
| RebootPending key exists | Yes / No | Registry |
| SoftwareDistribution size | ___ MB | File Explorer |
| wuauserv status | Running / Stopped | services.msc |
| Windows Update state | ___ | Settings → Windows Update |
| Last attempted update | ___ | Windows Update history |

---

### Phase 4: Run Cleanup Tool

1. Copy `CleanupTool.exe` to the VM
2. Run as administrator (right-click → Run as administrator)
3. Click `Scan system` — record detected state in UI
4. **Do NOT enable dry-run mode for this validation — this must be a real repair**
5. Click `Start repair`
6. Accept the confirmation dialog
7. Wait for all 8 steps to complete

**During repair — record:**
- [ ] Restore point step: Completed / Failed / Skipped
- [ ] Services stopped: Logged successfully?
- [ ] SoftwareDistribution rename: Logged successfully?
- [ ] catroot2 rename: Logged successfully?
- [ ] BITS reset output: ___________
- [ ] Services restarted: Logged successfully?
- [ ] DISM result: Completed / Failed / Exit code: ___
- [ ] SFC result: Completed / Failed / Exit code: ___
- [ ] Final result shown by app: ___________

---

### Phase 5: Record after-repair state

**Screenshot checklist:**
- [ ] Screenshot: `C:\Windows\` folder — shows `SoftwareDistribution.old-cleanup-tool-[timestamp]` folder
- [ ] Screenshot: `C:\Windows\System32\` — shows `catroot2.old-cleanup-tool-[timestamp]` folder
- [ ] Screenshot: `services.msc` — shows Windows Update service Running
- [ ] Screenshot: `C:\ProgramData\CleanupTool\Logs\` — shows log file
- [ ] Screenshot: Log file contents (first page and last page)

**Record:**

| Indicator | After repair | Source |
|-----------|--------------|--------|
| SoftwareDistribution.old-* exists | Yes / No | File Explorer |
| catroot2.old-* exists | Yes / No | File Explorer |
| wuauserv status | Running / Stopped | services.msc |
| RebootRequired key exists | Yes / No | Registry |
| Log file saved | Yes / No | File Explorer |

---

### Phase 6: Restart and check Windows Update

1. Restart the VM
2. Confirm the PC does not return to the "Working on updates" screen on reboot
3. After normal boot, open Windows Update (Settings → Windows Update)
4. Click `Check for updates`

**Record:**

| Check | Result |
|-------|--------|
| Boot returned to desktop (not update screen) | Yes / No |
| Windows Update successfully checked | Yes / No |
| Windows Update shows normal state | Yes / No |
| No loop back to update screen | Yes / No |

**Screenshot:**
- [ ] Screenshot: Windows Update showing successful check result after restart

---

### Phase 7: Record final validation result

**Validation result:**

```
Date: ___________
Windows version: ___________
OS build: ___________
Method used: A (real interruption) / B (simulated state)
VM hypervisor: ___________

Before repair:
  - RebootRequired key: Yes / No
  - SoftwareDistribution size: ___ MB
  - Windows Update state: ___________

Repair result:
  - All 8 steps: Completed / Partial / Failed
  - Any failed steps: ___________
  - DISM exit code: ___
  - SFC exit code: ___

After repair + restart:
  - Boot to desktop: Yes / No
  - Windows Update check: Succeeded / Failed
  - Update loop resolved: Yes / No / Partial

Log file: attached / path: ___________
Screenshots: attached / folder: ___________
```

---

## What we can claim based on validation

Claims are only made if the test proves them:

| Claim | Allowed if |
|-------|-----------|
| "Clears broken Windows Update state" | SoftwareDistribution and catroot2 were renamed successfully |
| "Resets Windows Update components" | Services stopped and restarted correctly |
| "Runs built-in Windows repair checks" | DISM and SFC completed and are logged |
| "Resolves the stuck update loop" | VM booted to desktop + Windows Update checked successfully after repair |
| "Detected pending update state" | UI showed a detected indicator before repair |

**We do NOT claim:**
- "Guaranteed to fix your problem" — results depend on the specific update and system state
- "Fixes 100% of cases" — some updates may require different repair paths
- "Official Microsoft tool" — it is not
- "Removes viruses or malware" — it does not
- "Speeds up your PC" — it does not

---

## Known limitations

1. **Locked files:** If Windows services do not fully stop, the SoftwareDistribution rename may fail because files are still locked. The tool logs this and continues. A manual restart and retry may be needed in this case.

2. **DISM requires internet (sometimes):** `DISM /RestoreHealth` may try to connect to Windows Update to download source files if the local component store is corrupted. If the system is offline or Windows Update itself is broken, DISM may fail. The tool logs this accurately.

3. **System Restore throttling:** Windows limits `Checkpoint-Computer` to once per 24 hours by default. The tool asks the user whether to continue without a restore point.

4. **Not a universal fix:** Cleanup Tool targets the broken-cache/pending-state class of Windows Update failures. It does not fix:
   - Hardware failures
   - Corrupted OS installations that require reinstall
   - Specific update bugs that require a Microsoft patch
   - Updates blocked by Group Policy

---

## Validation sign-off

Before any public release, this validation must be completed:

- [ ] Method A validation completed on Windows 10
- [ ] Method A validation completed on Windows 11
- [ ] All screenshots saved in `validation/` folder
- [ ] Log files saved in `validation/` folder
- [ ] Final result recorded above
- [ ] Claims on website match what the test proved

_Signed:_ _________________________  
_Date:_ ___________________________