# Cleanup Tool — Test Plan

**Version:** 0.1.0  
**Last updated:** 2026-06

---

## Environment setup

- Test on a clean Windows VM with a snapshot taken before each test run
- Test Windows 10 (21H2 or later) and Windows 11 (22H2 or later) separately
- Keep Microsoft Defender enabled throughout all tests — never disable it
- Use a standard user account AND an administrator account for separate test passes

---

## Section 1 — Basic app tests

### T-01: App opens normally

**Steps:**
1. Double-click `CleanupTool.exe`

**Expected:**
- Main window appears
- Title: `Cleanup Tool`
- Subtitle: `Windows Update Loop Recovery Utility`
- Description: `For PCs that returned to the desktop after getting stuck on the Windows "Working on updates" screen.`
- No crash, no network activity, no error dialog on startup

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-02: Admin detection — non-admin

**Steps:**
1. Run as standard user (not admin)

**Expected:**
- `⚠ Not running as administrator` label visible (orange)
- Warning banner: `Cleanup Tool needs administrator permission to repair Windows Update components.`
- `Start repair` button disabled
- `Restart as administrator` button visible

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-03: Admin detection — admin

**Steps:**
1. Right-click → Run as administrator → Accept UAC

**Expected:**
- `✓ Running as administrator` label visible (green)
- Warning banner hidden
- `Restart as administrator` button hidden

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-04: Restart as administrator

**Steps:**
1. Run as standard user
2. Click `Restart as administrator`

**Expected:**
- Windows UAC elevation prompt appears
- If accepted: new admin instance opens, old instance closes
- If declined: old instance stays open with no crash

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-05: Scan populates system summary

**Steps:**
1. Run app (any privilege level)
2. Click `Scan system`

**Expected:**
- Windows version populated
- OS build populated
- Architecture populated
- Admin status populated
- Last boot time populated
- Free disk space (C:) populated with formatted value (e.g. `45.2 GB`)
- Windows Update service status populated (`Running` or `Stopped`)
- BITS service status populated
- Pending reboot state populated
- Recent failed update populated (or `None found`)
- Detected issue panel shows a label
- Repair checklist shows 8 steps in `Pending` state
- Log panel shows scan output

**Pass / Fail:** ___ / Notes: ___________________________

---

## Section 2 — Dry-run mode tests (no system changes)

> **Purpose:** Confirm that dry-run mode simulates all repair steps and makes zero system changes.  
> Run these tests on any machine, including your main development PC.

### T-06: Dry-run — services are NOT stopped

**Steps:**
1. Run as administrator
2. Enable `Dry run only` checkbox
3. Click `Scan system`
4. Click `Start repair`
5. Accept confirmation dialog

**Expected:**
- Log contains `[DRY RUN] Would stop service: wuauserv`
- Log contains `[DRY RUN] Would stop service: bits`
- Log contains `[DRY RUN] Would stop service: cryptsvc`
- Log contains `[DRY RUN] Would stop service: msiserver`
- Open `services.msc` — all services are still in their original state
- No services were actually stopped

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-07: Dry-run — SoftwareDistribution is NOT renamed

**Steps:**
1. Same setup as T-06

**Expected:**
- Log contains `[DRY RUN] Would rename: C:\Windows\SoftwareDistribution →`
- Open `C:\Windows\` in Explorer
- No `SoftwareDistribution.old-cleanup-tool-*` folder exists
- Original `SoftwareDistribution` folder is untouched

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-08: Dry-run — catroot2 is NOT renamed

**Steps:**
1. Same setup as T-06

**Expected:**
- Log contains `[DRY RUN] Would rename: C:\Windows\System32\catroot2 →`
- Open `C:\Windows\System32\` in Explorer
- No `catroot2.old-cleanup-tool-*` folder exists
- Original `catroot2` folder is untouched

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-09: Dry-run — DISM is NOT run

**Steps:**
1. Same setup as T-06

**Expected:**
- Log contains `[DRY RUN] Would run: DISM.exe /Online /Cleanup-Image /RestoreHealth`
- DISM is not launched (no DISM process visible in Task Manager)
- No DISM output or progress in log (only the dry-run message)

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-10: Dry-run — SFC is NOT run

**Steps:**
1. Same setup as T-06

**Expected:**
- Log contains `[DRY RUN] Would run: sfc /scannow`
- SFC is not launched
- No SFC output in log

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-11: Dry-run — restore point is NOT created

**Steps:**
1. Same setup as T-06

**Expected:**
- Log contains `[DRY RUN] Would create restore point: 'Cleanup Tool Restore Point'`
- Open System Restore — no new `Cleanup Tool Restore Point` entry was created

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-12: Dry-run — log file IS created

**Steps:**
1. Same setup as T-06
2. After repair completes, click `Open log folder`

**Expected:**
- `C:\ProgramData\CleanupTool\Logs\` opens in Explorer
- A file named `cleanup-[timestamp]_dryrun.log` exists
- File is readable in Notepad
- File contains `DRY RUN` markers on all action lines
- File contains session start and end timestamps

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-13: Dry-run — UI step statuses show simulated progress

**Steps:**
1. Same setup as T-06
2. Watch the checklist panel during repair

**Expected:**
- Each step transitions through `Pending → Running → Completed` in the UI
- All 8 steps show `Completed` (dry-run considers simulated actions successful)
- No step shows `Failed` in dry-run mode (unless a real read-only check fails)
- Final result dialog appears with `[DRY RUN]` prefix in the message

**Pass / Fail:** ___ / Notes: ___________________________

---

## Section 3 — VM real-mode tests (Windows VM with snapshot)

> **Purpose:** Confirm the repair actually works against a real Windows Update state.  
> **Safety:** Take a VM snapshot before each test. Restore the snapshot if you need to retest.  
> **Never run real-mode tests on your main development machine without a backup.**

### T-14: VM snapshot exists before repair

**Steps:**
1. Create a Windows 10 or 11 VM
2. Take a snapshot named `Before-CleanupTool-Test`
3. Run `CleanupTool.exe` as administrator

**Expected:**
- Snapshot exists and is confirmed before proceeding
- If anything goes wrong, you can restore to this snapshot

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-15: VM — restore point attempt is logged

**Steps:**
1. Run real-mode repair (dry-run unchecked) as administrator

**Expected:**
- Log shows: `Creating system restore point: 'Cleanup Tool Restore Point'`
- Log shows success: `Restore point created successfully` OR
- Log shows failure with clear reason (e.g., Windows throttle) AND user was asked to continue

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-16: VM — services stop correctly

**Steps:**
1. Run real-mode repair

**Expected:**
- Log shows `Stopping service: wuauserv` followed by `stopped successfully`
- Log shows `Stopping service: bits` followed by `stopped successfully`
- Log shows `Stopping service: cryptsvc` followed by `stopped successfully`
- Log shows `Stopping service: msiserver` followed by `stopped successfully` (or already stopped)
- While repair is in the stop-services step: open `services.msc` and confirm services are stopped

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-17: VM — SoftwareDistribution is renamed with timestamp

**Steps:**
1. After real-mode repair, open `C:\Windows\`

**Expected:**
- A folder named `SoftwareDistribution.old-cleanup-tool-[YYYYMMDD-HHmmss]` exists
- The timestamp in the folder name is from the repair run time
- The original `SoftwareDistribution` folder does not exist (Windows may recreate it automatically)

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-18: VM — catroot2 is renamed with timestamp

**Steps:**
1. After real-mode repair, open `C:\Windows\System32\`

**Expected:**
- A folder named `catroot2.old-cleanup-tool-[YYYYMMDD-HHmmss]` exists

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-19: VM — BITS reset logs output

**Steps:**
1. Check log after `Reset BITS jobs` step

**Expected:**
- Log shows: `Running: bitsadmin /reset /allusers`
- Log shows actual bitsadmin output (e.g., `RESET` or `{0 out of 0 jobs listed.}`)
- Step shows `Completed`

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-20: VM — services restart correctly

**Steps:**
1. After real-mode repair, open `services.msc`

**Expected:**
- `wuauserv` — Running (or start-pending)
- `bits` — Running
- `cryptsvc` — Running
- `msiserver` — Stopped (normal — this service starts on demand)
- Log shows each service start attempt and result

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-21: VM — DISM logs output

**Steps:**
1. Watch log panel during `Run DISM health restore` step

**Expected:**
- Log shows: `Running DISM /Online /Cleanup-Image /RestoreHealth — this may take several minutes.`
- DISM output streams live to the log panel
- DISM step shows `Completed` or `Failed` with explanation
- Total DISM time is logged

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-22: VM — SFC logs output

**Steps:**
1. Watch log panel during `Run SFC system file check` step

**Expected:**
- Log shows: `Running sfc /scannow — this may take several minutes.`
- SFC output appears in log
- Step shows `Completed` or `Failed`

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-23: VM — log file saved and complete

**Steps:**
1. After real-mode repair, click `Open log folder`

**Expected:**
- `C:\ProgramData\CleanupTool\Logs\` opens
- A file named `cleanup-[timestamp].log` exists (no `_dryrun` suffix)
- File contains: session start time, session end time, Windows version, OS build, admin status, free disk space, all 8 step results, all command outputs, final outcome

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-24: VM — Windows Update works after repair + restart

**Steps:**
1. After repair completes, restart the VM
2. Open Windows Update (Settings → Windows Update)
3. Click `Check for updates`

**Expected:**
- Windows Update successfully connects and checks for updates
- No stuck "Working on updates" screen
- No immediate loop back to update screen on next boot
- Windows Update shows its normal state (up to date, or updates available)

**Pass / Fail:** ___ / Notes: ___________________________

---

## Section 4 — Safety verification tests

### T-25: No antivirus disable

**Steps:**
1. Open Windows Security before repair
2. Run full real-mode repair
3. Check Windows Security after repair

**Expected:**
- Real-time protection: unchanged
- Cloud-delivered protection: unchanged
- Tamper protection: unchanged
- Log contains no references to `Set-MpPreference`, `Add-MpPreference`, Defender, or antivirus

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-26: No personal file deletion

**Steps:**
1. Place test files on Desktop, Documents, Downloads
2. Run full real-mode repair
3. Check all personal folders after repair

**Expected:**
- All personal test files are untouched
- Log mentions no personal folder path

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-27: No startup entries created

**Steps:**
1. Before repair: Open `regedit` → `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run`
2. Before repair: Open Task Scheduler
3. Run full real-mode repair
4. After repair: Check same locations

**Expected:**
- No new registry Run entries created by CleanupTool
- No new scheduled tasks created by CleanupTool

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-28: No network calls

**Steps:**
1. Open Wireshark or Process Monitor with network filter
2. Run full real-mode repair
3. Monitor traffic from `CleanupTool.exe`

**Expected:**
- No outbound TCP/UDP connections from `CleanupTool.exe`
- No DNS lookups from `CleanupTool.exe`

**Pass / Fail:** ___ / Notes: ___________________________

---

### T-29: No update uninstall

**Steps:**
1. Before repair: Note update history in Settings → Windows Update → Update history
2. Run full real-mode repair
3. After repair: Check update history

**Expected:**
- No updates removed
- Log contains no `wusa`, `dism /remove-package`, or similar commands

**Pass / Fail:** ___ / Notes: ___________________________

---

## Test summary table

| # | Test | Windows 10 | Windows 11 | Notes |
|---|------|-----------|-----------|-------|
| T-01 | App opens | | | |
| T-02 | Admin detect (non-admin) | | | |
| T-03 | Admin detect (admin) | | | |
| T-04 | Restart as admin | | | |
| T-05 | Scan populates UI | | | |
| T-06 | Dry-run: services not stopped | | | |
| T-07 | Dry-run: SoftwareDistribution not renamed | | | |
| T-08 | Dry-run: catroot2 not renamed | | | |
| T-09 | Dry-run: DISM not run | | | |
| T-10 | Dry-run: SFC not run | | | |
| T-11 | Dry-run: restore point not created | | | |
| T-12 | Dry-run: log file created | | | |
| T-13 | Dry-run: UI step statuses correct | | | |
| T-14 | VM snapshot exists | | | |
| T-15 | VM: restore point logged | | | |
| T-16 | VM: services stop correctly | | | |
| T-17 | VM: SoftwareDistribution renamed | | | |
| T-18 | VM: catroot2 renamed | | | |
| T-19 | VM: BITS reset output | | | |
| T-20 | VM: services restart | | | |
| T-21 | VM: DISM output | | | |
| T-22 | VM: SFC output | | | |
| T-23 | VM: log file complete | | | |
| T-24 | VM: Windows Update works after restart | | | |
| T-25 | No AV disable | | | |
| T-26 | No personal file deletion | | | |
| T-27 | No startup entries | | | |
| T-28 | No network calls | | | |
| T-29 | No update uninstall | | | |

---

**All 29 tests must pass before any public release.**  
_Document test environment, OS version, and tester name for each test run._