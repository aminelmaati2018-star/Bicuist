# Cleanup Tool — Diagnostic Cause Analysis

**Version:** 0.1.0

---

## Purpose

After scanning the system, Cleanup Tool runs a read-only diagnostic analysis that tries to identify the most likely source of the Windows Update loop problem. This helps users understand what happened and what to do next.

The diagnosis uses observable system evidence — it never invents causes or claims certainty.

---

## Important language rule

The diagnostic system only uses evidence-based language:

| Allowed | Forbidden |
|---------|-----------|
| "Likely cause" | "Guaranteed cause" |
| "Possible cause" | "Definitely fixed" |
| "Based on the evidence found" | "Your PC is broken" |
| "Evidence found" | "Your disk is failing" (without High confidence) |
| "Recommended next step" | "100% fixed" |

---

## Confidence levels

| Level | Meaning |
|-------|---------|
| **High** | Strong, direct evidence observed — this category is almost certainly involved |
| **Medium** | Moderate evidence — this category is likely contributing |
| **Low** | Weak or indirect signal — worth noting but not actionable on its own |

---

## Warning levels

| Level | What it means for the user |
|-------|---------------------------|
| **None** | Normal repair path — proceed |
| **Advisory** | Informational — repair can proceed, but read the recommended steps |
| **Caution** | Review before repair — this category needs extra care |
| **StopAndReview** | Back up files and seek OEM/Microsoft guidance before repairing |

---

## The 8 diagnosis categories

### Category 1: Windows Update cache or pending-state corruption

**What it detects:**
- Pending Windows Update reboot registry flag (`RebootRequired` key exists)
- Component-based servicing reboot pending (`RebootPending` key exists)
- SoftwareDistribution folder with content (incomplete update download)
- Windows Update service is stopped
- Recent failed update in Windows Update history
- After repair: SoftwareDistribution/catroot2 folders were successfully renamed

**What Cleanup Tool can do:**
Rename SoftwareDistribution and catroot2, reset BITS jobs, restart Windows Update services.

**What may need manual action:**
If Windows Update continues to fail after repair, the specific update may have a known Microsoft issue.

**Recommended next step:**
Restart PC → Check Windows Update → If updates download/install normally, broken cache was the cause.

---

### Category 2: Possible Windows component store corruption

**What it detects:**
- DISM output mentions "corruption" or "component store corruption detected"
- DISM output contains error code `0x800f...`
- DISM repair step failed
- CBS.log exists (may contain component store error history)

**What Cleanup Tool can do:**
Run DISM `/Online /Cleanup-Image /RestoreHealth` to attempt component store repair.

**What may need manual action:**
If DISM fails (no internet, unreachable source), you may need to run DISM with a Windows ISO or contact Microsoft support.

**Recommended next steps:**
1. Restart PC after repair
2. Check Windows Update
3. If DISM failed: check internet connection and try again
4. Review `C:\Windows\Logs\CBS\CBS.log` for errors if issues persist

---

### Category 3: Possible Windows system file corruption

**What it detects:**
- SFC output says "found corrupt files and successfully repaired them"
- SFC output says "found corrupt files but was unable to fix some of them"

**What Cleanup Tool can do:**
Run SFC `/scannow` to detect and repair protected Windows system files.

**What may need manual action:**
If SFC cannot repair some files, run DISM RestoreHealth first, then SFC again. Review `C:\Windows\Logs\CBS\CBS.log` for the specific files.

**Warning level:** Caution if SFC found files it could not repair.

---

### Category 4: Possible disk space or filesystem issue

**What it detects:**
- Very low free disk space on C: (< 5 GB → High confidence, < 15 GB → Medium)
- Disk or filesystem errors in System event log (last 7 days)

**What Cleanup Tool can do:**
Cleanup Tool does not repair disk hardware. Clearing Windows Update cache may free some space.

**What may need manual action:**
Back up files immediately if disk errors are detected. Run `chkdsk /r C:` or use the PC manufacturer's disk diagnostics.

**Warning level:** Caution if disk errors found or < 5 GB free.
**Important:** If `StopAndReview` level is reached, do not force updates until disk health is confirmed.

---

### Category 5: Possible driver, BIOS, or firmware conflict

**What it detects:**
- Driver or firmware update failure in Windows Update history
- Driver or firmware related errors in system event log (last 14 days)

**What Cleanup Tool can do:**
Cleanup Tool does not update drivers or BIOS. Clearing the update state may unblock the failed update.

**What may need manual action:**
Check the PC manufacturer's support page for official BIOS and driver updates. Never use random driver updater tools.

**Warning level:** Advisory.

---

### Category 6: Possible BitLocker, TPM, or Secure Boot conflict

**What it detects:**
- `HKLM\SYSTEM\CurrentControlSet\Control\BitLockerStatus` registry key exists
- BitLocker Volume Encryption driver (`fvevol`) is loaded
- TPM or Secure Boot related update failure in Windows Update history

**Note:** BitLocker being enabled is not automatically a problem. It is flagged as Advisory unless combined with a TPM/Secure Boot update failure.

**What Cleanup Tool can do:**
Cleanup Tool does not modify BitLocker, TPM, or Secure Boot settings.

**What may need manual action:**
Save the BitLocker recovery key before repair. Follow Microsoft or OEM guidance if BitLocker/Secure Boot is blocking the update.

**Warning level:** Advisory (Low confidence) or Caution (with update failure evidence).

---

### Category 7: Known affected update (KB match)

**What it detects:**
- A KB number in Windows Update history matches an entry in `known-issues.json`
- The OS build matches the known issue rule

**Important:** This category only fires when a real match is found. It never invents KB matches.
Currently `known-issues.json` is empty — no known issues are configured.

**What Cleanup Tool can do:**
Show the known issue title and safe repair path. The standard reset sequence is still recommended.

**How to add known issues:**
Edit `src/CleanupTool/known-issues.json`. Example:
```json
{
  "knownIssues": [
    {
      "kb": "KB1234567",
      "windowsBuild": "19045",
      "title": "Description of the issue",
      "symptoms": ["stuck-working-on-updates"],
      "safeRepairPath": "windows-update-state-reset"
    }
  ]
}
```

---

### Category 8: Unknown or mixed cause

**When it appears:**
No medium or high confidence findings in any other category. Multiple weak signals but no conclusive evidence.

**What Cleanup Tool can do:**
Run the standard Windows Update reset sequence — it helps with many common update loop causes even without a known specific cause.

**Recommended next steps:**
1. Restart and check Windows Update again
2. Save the log file for reference
3. Note any exact error codes shown by Windows Update
4. If repeated failures continue, consult Microsoft support or a professional

---

## What the diagnosis cannot guarantee

- It cannot guarantee it identified the exact cause
- It cannot guarantee the repair will fix the issue
- It cannot detect all hardware failures
- It does not have access to all Windows internals without administrator permissions
- It cannot diagnose server-side or Microsoft-side Windows Update issues
- It cannot detect all driver conflicts

---

## How the diagnosis integrates with repair

### In the UI (after scan):
The "Likely problem source" panel appears after scan completes showing:
- Primary cause with confidence level
- Evidence bullets
- Recommended next steps
- Caution/warning banner if a higher-risk condition is detected

### Safety rule:
If disk failure or `StopAndReview` level is detected:
- The UI shows a caution warning
- The user is advised to back up files before repair
- Repair can still proceed (Cleanup Tool does not block it), but the user is informed

### In headless --diagnose-only mode:
```powershell
dotnet run --project src\CleanupTool.App\CleanupTool.App.csproj -- --diagnose-only
```
Writes:
- `C:\ProgramData\CleanupTool\TestResults\diagnosis-[timestamp].json`
- `C:\ProgramData\CleanupTool\Logs\cleanup-[timestamp].log`

---

## Testing the diagnosis

### Automated test:
```powershell
dotnet run --project src\CleanupTool.App\CleanupTool.App.csproj -- --diagnose-only
```
Expected: `Passed: true`, `DiagnosisCompleted: true`, evidence array populated, recommendations present.

### Manual test:
1. Run Cleanup Tool UI
2. Click "Scan system"
3. The "Likely problem source" panel appears
4. Verify the cause, confidence, and evidence are appropriate for the system state
5. Verify wording uses "Likely", "Possible", "Based on the evidence found" — never "guaranteed"

---

## Evidence sources (all read-only)

| Source | What is read |
|--------|-------------|
| Registry | RebootRequired, RebootPending, BitLockerStatus, fvevol |
| Filesystem | SoftwareDistribution folder, catroot2 folder, CBS.log |
| Windows Services | wuauserv status |
| Windows Update history | Title, KB number, result code |
| System event log | Disk errors, driver/firmware errors (last 7-14 days) |
| DISM output | Corruption keywords, error codes |
| SFC output | Repair outcome keywords |
| known-issues.json | KB/build matching |

---

## Confidence scoring reference (internal)

Each category accumulates signal points from evidence. Thresholds:

| Points | Confidence |
|--------|-----------|
| ≥ 5 | High |
| ≥ 2 | Medium |
| 1 | Low |
| 0 | No evidence (finding not shown) |

Signal weights vary by evidence strength. A pending reboot registry key = 2 points. DISM corruption detection = 4 points. A successful folder rename after repair = 3 points.