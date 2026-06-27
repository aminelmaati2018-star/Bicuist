# Cleanup Tool — Static Audit

**Version:** 0.1.0  
**Audit type:** Manual static review of all source files  
**Audit date:** 2026-06  
**Auditor:** Project author (pre-release self-audit)

This document records every file reviewed, every command used, every service touched, every folder touched, every registry key read, and every safety property verified. It must be re-reviewed before each release.

---

## Files reviewed

| File | Role |
|------|------|
| `src/CleanupTool/Program.cs` | Entry point |
| `src/CleanupTool/MainForm.cs` | UI logic, button handlers |
| `src/CleanupTool/MainForm.Designer.cs` | WinForms layout |
| `src/CleanupTool/Services/AdminService.cs` | UAC detection, runas relaunch |
| `src/CleanupTool/Services/SystemInfoService.cs` | Read-only system scan |
| `src/CleanupTool/Services/WindowsUpdateDetector.cs` | Interprets scan results |
| `src/CleanupTool/Services/CommandRunner.cs` | Runs shell commands, captures output |
| `src/CleanupTool/Services/ServiceManager.cs` | Stops/starts Windows Update services |
| `src/CleanupTool/Services/RestorePointService.cs` | Creates restore point |
| `src/CleanupTool/Services/RepairEngine.cs` | Orchestrates repair steps |
| `src/CleanupTool/Services/LogService.cs` | Writes log to disk and UI |
| `src/CleanupTool/Models/RepairStep.cs` | Step status model |
| `src/CleanupTool/Models/RepairResult.cs` | Repair outcome model |
| `src/CleanupTool/Models/SystemSnapshot.cs` | System state model |
| `src/CleanupTool/known-issues.json` | Empty — no KB entries hardcoded |
| `src/CleanupTool/app.manifest` | UAC manifest (asInvoker) |
| `src/CleanupTool/CleanupTool.csproj` | Project configuration |

---

## Commands used by the tool

Every command the tool can run is listed below. No other commands are executed.

| Command | When | Purpose |
|---------|------|---------|
| `powershell.exe -Command "Checkpoint-Computer ..."` | Repair step 1 | Create restore point |
| `powershell.exe -Command "$session = New-Object -ComObject Microsoft.Update.Session ..."` | Scan only | Read Windows Update history (read-only COM query) |
| `bitsadmin /reset /allusers` | Repair step 4 | Clear stuck BITS jobs |
| `DISM.exe /Online /Cleanup-Image /RestoreHealth` | Repair step 6 | Windows built-in image repair |
| `sfc /scannow` | Repair step 7 | Windows built-in system file check |

**All commands are standard Windows built-in tools.**  
**No third-party executables are downloaded or run.**  
**No commands are dynamically constructed from user input.**  
**No commands touch antivirus, Defender, firewall, or network settings.**

---

## Services touched

| Service name | Stop | Start | Purpose |
|-------------|------|-------|---------|
| `wuauserv` | ✓ | ✓ | Windows Update — must be stopped to rename SoftwareDistribution |
| `bits` | ✓ | ✓ | Background Intelligent Transfer — clears stuck download jobs |
| `cryptsvc` | ✓ | ✓ | Cryptographic Services — must be stopped to rename catroot2 |
| `msiserver` | ✓ | ✓ | Windows Installer — stopped as part of update state reset |

**No other services are stopped, started, disabled, or modified.**  
**Services are stopped only long enough to rename the cache folders, then restarted.**  
**If a service is already stopped, that is logged and treated as success (no double-stop).**

---

## Folders touched

| Folder | Action | Condition |
|--------|--------|-----------|
| `C:\Windows\SoftwareDistribution` | Renamed to `SoftwareDistribution.old-cleanup-tool-[timestamp]` | Only if folder exists |
| `C:\Windows\System32\catroot2` | Renamed to `catroot2.old-cleanup-tool-[timestamp]` | Only if folder exists |
| `C:\ProgramData\CleanupTool\Logs\` | Created; log file written | Always (for logging) |

**Renaming is used instead of deletion so the data can be recovered if needed.**  
**No other folders are created, deleted, renamed, or modified.**  
**Personal folders (Desktop, Documents, Downloads, Pictures, etc.) are never accessed.**  
**Program Files is never accessed.**  
**AppData is never accessed.**

---

## Registry keys READ (read-only)

| Key | What we check | Purpose |
|-----|---------------|---------|
| `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion` | `ProductName`, `DisplayVersion`, `CurrentBuild`, `UBR` | Display OS version in UI |
| `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired` | Key existence | Detect pending Windows Update reboot |
| `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending` | Key existence | Detect component-based servicing pending reboot |
| `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager` | `PendingFileRenameOperations` value | Detect pending file rename operations |

---

## Registry keys WRITTEN

**None.** Cleanup Tool does not write to, create, or delete any registry keys.

This includes:
- No `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run` entries
- No `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run` entries
- No Windows services registry keys
- No firewall exception entries
- No Windows Defender exclusions

---

## Network behavior

**No network calls of any kind.**

Verified by code review:
- `CommandRunner.cs` does not use `HttpClient`, `WebClient`, `Socket`, `TcpClient`, or any networking API
- `RepairEngine.cs` does not call any remote endpoint
- `LogService.cs` writes only to local disk
- `SystemInfoService.cs` uses WMI (local only) and PowerShell COM (local only)
- No NuGet package used by the app makes runtime network calls
- The app does not check for updates to itself
- The app does not send telemetry

To verify at runtime: run the app under Process Monitor (procmon) or Wireshark and confirm no outbound connections from `CleanupTool.exe`.

---

## Startup / persistence behavior

**None.**

Cleanup Tool does not create:
- Registry `Run` or `RunOnce` keys
- Scheduled tasks (`schtasks` is not called)
- Windows services
- Startup folder shortcuts
- Boot-time entries of any kind

Once the user closes the app, it is completely gone from memory. It leaves only:
- The log file at `C:\ProgramData\CleanupTool\Logs\`
- The renamed SoftwareDistribution/catroot2 folders (which Windows Update recreates automatically)

---

## Antivirus / Windows Defender behavior

**Never disables, modifies, or interacts with antivirus or Windows Defender.**

Cleanup Tool does not:
- Call `Set-MpPreference`
- Call `Add-MpPreference`
- Disable real-time protection
- Create Defender exclusions
- Communicate with Windows Security Center API to change protection state
- Ask or instruct the user to disable antivirus

The user is explicitly told to **keep antivirus enabled** during repair.

Note: Some antivirus programs may flag the SoftwareDistribution folder rename as suspicious behavior. This is a known false positive pattern for Windows Update repair tools. If this happens, the log will show the rename attempt and result. The repair continues regardless — the antivirus is not bypassed.

---

## Update uninstall behavior

**Never uninstalls Windows updates.**

The tool does not call:
- `wusa.exe /uninstall`
- `DISM.exe /Remove-Package`
- Any update removal API

---

## Personal data behavior

**No personal data is accessed or collected.**

The log file records:
- Windows version, OS build, architecture (system info, not personal)
- Admin status (yes/no)
- Free disk space on C: (aggregate, not file names or contents)
- Service states (system info)
- Registry key existence (yes/no, not values)
- Command output from DISM/SFC (system repair output)

The log file is stored locally at `C:\ProgramData\CleanupTool\Logs\` and is never uploaded anywhere.

---

## Safety assertions summary

| Property | Status |
|----------|--------|
| No network calls | ✅ Confirmed by code review |
| No startup/persistence | ✅ Confirmed by code review |
| No AV/Defender disabling | ✅ Confirmed by code review |
| No personal file access | ✅ Confirmed by code review |
| No update uninstall | ✅ Confirmed by code review |
| No registry writes | ✅ Confirmed by code review |
| No bundled software | ✅ Confirmed by code review |
| No hidden commands | ✅ All commands listed above |
| Dry-run mode available | ✅ All repair steps check `dryRun` flag |
| Restore point before changes | ✅ Step 1 of repair sequence |
| User confirmation before repair | ✅ Modal dialog required |
| All errors logged | ✅ LogService writes errors with [ERROR] prefix |

---

## Pre-release audit actions required

Before publishing any release:

1. Re-run this audit against the final build source
2. Run Process Monitor / Wireshark during a full repair to verify no network calls at runtime
3. Confirm no new registry writes by running the repair in a VM and diffing the registry before/after
4. Run the published EXE through VirusTotal and record the report URL
5. Record the SHA-256 hash of the final EXE
6. Update `RELEASE_CHECKLIST.md` with results

---

_This document is part of the Cleanup Tool release process. It must not be omitted or skipped before any public release._