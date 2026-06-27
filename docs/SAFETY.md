# Cleanup Tool — Safety Documentation

This document describes exactly what Cleanup Tool touches, what it runs, and what it never touches.

---

## Safe repair actions

Every action Cleanup Tool takes is listed below. No hidden actions occur.

### 1. System Restore Point (before any changes)

- **Action:** Creates a Windows System Restore point
- **Method:** PowerShell `Checkpoint-Computer -Description "Cleanup Tool Restore Point" -RestorePointType "MODIFY_SETTINGS"`
- **Why:** Gives you a safety net before folder renames
- **If it fails:** Logs the failure and asks you whether to continue — does not proceed silently

### 2. Stop Windows Update services

- **Services stopped:** `wuauserv`, `bits`, `cryptsvc`, `msiserver`
- **Method:** `System.ServiceProcess.ServiceController` (standard .NET API)
- **Timeout:** 30 seconds per service
- **If it fails:** Logs the failure and continues — does not force-kill arbitrary processes
- **Dry run:** Only logs what would be stopped — no actual stop

### 3. Rename SoftwareDistribution folder

- **Folder:** `C:\Windows\SoftwareDistribution`
- **Action:** Renamed to `C:\Windows\SoftwareDistribution.old-cleanup-tool-[timestamp]`
- **Why renamed instead of deleted:** The folder can be recovered if needed
- **If rename fails:** Logs the failure clearly — continues repair
- **Dry run:** Only logs what would be renamed — no actual rename

### 4. Rename catroot2 folder

- **Folder:** `C:\Windows\System32\catroot2`
- **Action:** Renamed to `C:\Windows\System32\catroot2.old-cleanup-tool-[timestamp]`
- **Why:** catroot2 holds cryptographic catalog data for Windows Update — renaming forces a fresh rebuild
- **If rename fails:** Logs the failure clearly — continues repair
- **Dry run:** Only logs what would be renamed — no actual rename

### 5. Reset BITS jobs

- **Command:** `bitsadmin /reset /allusers`
- **Why:** Clears stuck Background Intelligent Transfer Service jobs that may be blocking Windows Update
- **Output:** Captured and shown in log
- **Dry run:** Only logs what would be run — command not executed

### 6. Restart Windows Update services

- **Services started:** `cryptsvc`, `bits`, `wuauserv`, `msiserver` (in dependency order)
- **Method:** `System.ServiceProcess.ServiceController`
- **Timeout:** 30 seconds per service
- **If it fails:** Logged clearly
- **Dry run:** Only logs what would be started — no actual start

### 7. DISM RestoreHealth

- **Command:** `DISM.exe /Online /Cleanup-Image /RestoreHealth`
- **Why:** Windows' own built-in image repair tool — checks and repairs the Windows component store
- **Output:** Captured live and shown in log
- **Dry run:** Only logs what would be run — command not executed
- **Note:** DISM may take 10–30 minutes depending on system state

### 8. SFC scannow

- **Command:** `sfc /scannow`
- **Why:** Windows' own built-in system file checker — scans and repairs protected Windows system files
- **Output:** Captured and shown in log
- **Dry run:** Only logs what would be run — command not executed
- **Note:** SFC may take 5–20 minutes

### 9. Log generation

- **Log location:** `C:\ProgramData\CleanupTool\Logs\cleanup-[timestamp].log`
- **Contents:** Start/end times, Windows version, OS build, admin status, every command run, all output, all errors, final result
- **Network:** Logs are stored locally — no uploads, no telemetry

---

## Folders touched

| Folder | Action | Condition |
|--------|--------|-----------|
| `C:\Windows\SoftwareDistribution` | Renamed (not deleted) | Only if exists |
| `C:\Windows\System32\catroot2` | Renamed (not deleted) | Only if exists |
| `C:\ProgramData\CleanupTool\Logs\` | Created (log file written) | Always |

**All other folders are never touched.**

---

## Services touched

| Service | Stop | Start |
|---------|------|-------|
| `wuauserv` (Windows Update) | ✓ | ✓ |
| `bits` (BITS) | ✓ | ✓ |
| `cryptsvc` (Cryptographic Services) | ✓ | ✓ |
| `msiserver` (Windows Installer) | ✓ | ✓ |

**No other services are stopped or started.**

---

## Commands used

| Command | Purpose |
|---------|---------|
| `Checkpoint-Computer` (PowerShell) | Create restore point |
| `bitsadmin /reset /allusers` | Reset BITS jobs |
| `DISM.exe /Online /Cleanup-Image /RestoreHealth` | Windows image repair |
| `sfc /scannow` | Windows system file check |
| `powershell -Command` | Read Windows Update history (read-only) |

All commands are standard Windows built-in tools. No third-party executables are used.

---

## What is NEVER touched

- ✗ Personal files (Documents, Desktop, Downloads, Pictures, etc.)
- ✗ Installed programs (Program Files, etc.)
- ✗ Antivirus software
- ✗ Windows Defender settings
- ✗ Windows Update enabled/disabled setting
- ✗ Network adapters or firewall
- ✗ User accounts or passwords
- ✗ Browser data
- ✗ Startup entries (registry Run keys, Task Scheduler)
- ✗ Windows services not in the list above
- ✗ System32 files outside of the catroot2 folder rename

---

## Why logs are generated

Logs exist so you can:
1. Review exactly what Cleanup Tool did
2. Show the log to a technician if needed
3. Verify no unexpected actions occurred
4. Check command output (DISM/SFC results)

Logs are stored only on your PC. They are never uploaded anywhere.

---

## Why you should keep your antivirus enabled

Cleanup Tool does not require you to disable your antivirus. Keep it enabled throughout the repair process.

Some antivirus programs may initially detect the folder rename (SoftwareDistribution → SoftwareDistribution.old-...) as suspicious. This is a known false positive pattern for update repair tools. If your antivirus blocks the rename, it will be logged and the repair will continue with the remaining steps.

---

## No startup persistence

Cleanup Tool does not create:
- Registry `Run` or `RunOnce` entries
- Scheduled tasks
- Background services
- Startup folders shortcuts

Once you close Cleanup Tool, it stops completely.

---

## No network calls

Cleanup Tool makes no network calls of any kind. No telemetry. No update checks. No data collection. The application is fully offline.