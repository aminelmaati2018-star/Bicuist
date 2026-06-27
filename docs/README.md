# Cleanup Tool / Bicuist
## Windows Update Loop Recovery Utility

> **For agents / developers:** Start with **[AGENT_HANDOFF.md](./AGENT_HANDOFF.md)** — architecture, DI, testing, branding, and safety contracts.

**Version:** 0.1.0

---

### What is Cleanup Tool?

Cleanup Tool is a Windows desktop utility built for PCs that were stuck on the **"Working on updates"** screen (at 70%, 100%, or another frozen percentage) and then had Windows forcefully returned to the desktop.

After that forced return, the PC is often left in a **broken Windows Update state** — the stuck update still appears pending, the PC may reboot into the update loop again, and Windows Update may fail or freeze on the next check.

Cleanup Tool is built to **stop that loop** by clearing the broken pending update state and running Windows' own built-in repair tools.

---

### What problem does Cleanup Tool target?

**Specifically:**
- Stuck "Working on updates" screen that required a forced restart
- PC returned to the desktop but Windows Update is still in a broken pending state
- Windows Update keeps looping, failing, or freezing on the next attempt

**Cleanup Tool is NOT:**
- A generic PC booster
- An antivirus
- A fake cleaner
- A Microsoft official tool
- A program that claims to fix things it does not actually fix

---

### What does Cleanup Tool actually do?

In order:

1. **Creates a system restore point** (before making any changes)
2. **Scans** your system for signs of stuck Windows Update state (read-only, no changes)
3. **Stops Windows Update services** (wuauserv, bits, cryptsvc, msiserver)
4. **Renames** the Windows Update cache folders (SoftwareDistribution, catroot2) so Windows Update starts fresh — renaming, not permanent deletion
5. **Resets BITS jobs** (`bitsadmin /reset /allusers`)
6. **Restarts Windows Update services** in the correct dependency order
7. **Runs DISM** (`DISM.exe /Online /Cleanup-Image /RestoreHealth`) — Windows' own image repair tool
8. **Runs SFC** (`sfc /scannow`) — Windows' own system file checker
9. **Saves a full log** to `C:\ProgramData\CleanupTool\Logs\`

---

### What does Cleanup Tool NOT do?

- ❌ Does NOT disable your antivirus
- ❌ Does NOT ask you to disable Windows Defender
- ❌ Does NOT delete personal files
- ❌ Does NOT remove installed programs
- ❌ Does NOT install additional software
- ❌ Does NOT add startup entries
- ❌ Does NOT add background services
- ❌ Does NOT make internet/network calls
- ❌ Does NOT collect personal data
- ❌ Does NOT claim to be a Microsoft official tool
- ❌ Does NOT uninstall updates automatically

---

### Why does Cleanup Tool need administrator permission?

The repair actions (stopping Windows services, renaming system folders, running DISM/SFC) require administrator access.

Cleanup Tool uses the standard Windows UAC elevation prompt — you control when elevation happens by clicking **"Restart as administrator."**

Without admin permissions, Cleanup Tool runs in **read-only scan mode** only.

---

### Does Cleanup Tool disable my antivirus?

**No.** Cleanup Tool does not touch antivirus software at all. Keep your antivirus enabled during and after the repair.

---

### Does Cleanup Tool delete personal files?

**No.** Cleanup Tool only renames two specific Windows Update cache folders:
- `C:\Windows\SoftwareDistribution` → renamed with a timestamp suffix
- `C:\Windows\System32\catroot2` → renamed with a timestamp suffix

It does not touch your Documents, Desktop, Downloads, Photos, or any other personal folder.

---

### Does Cleanup Tool install anything else?

**No.** Cleanup Tool installs nothing. It does not bundle any software, browser extensions, toolbars, or services.

---

### Log file location

Logs are saved to:

```
C:\ProgramData\CleanupTool\Logs\cleanup-[timestamp].log
```

Logs include:
- Start and end times
- Windows version and OS build
- Admin status
- Free disk space on C:
- Detected Windows Update state
- Every command run and its full output
- Every error encountered
- Final repair outcome

---

### Build instructions

**Requirements:**
- Windows 10 or Windows 11
- .NET 8 SDK — https://dotnet.microsoft.com/en-us/download/dotnet/8.0
  *(The project targets `net8.0-windows`. .NET 8 is the minimum required SDK to build.)*

**Restore and build:**

```powershell
cd C:\Users\amine\Desktop\CleanupTool
dotnet restore
dotnet build
```

**Run directly:**

```powershell
dotnet run --project src\CleanupTool.App\CleanupTool.App.csproj
```

**Publish as self-contained single EXE:**

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish-release.ps1
```

The published EXE will be at:
```
release\CleanupTool.exe
```

---

### Dry-run mode

Before running a real repair, enable the **"Dry run only"** checkbox in the UI. Dry-run mode simulates all actions and logs what would happen without making any system changes. No services are stopped, no folders are renamed, no DISM/SFC runs.

---

### After repair

After the repair completes, **restart your PC** and then open Windows Update to check its status. The repair clears the broken pending update state so Windows Update can start fresh. It does not guarantee any specific Windows Update outcome — review the log and check Windows Update after restarting.

---

### Documentation

| File | Contents |
|------|----------|
| `docs/AGENT_HANDOFF.md` | **Start here for agents** — architecture, DI, tests, safety, branding |
| `docs/README.md` | This file — what the tool does and how to build it |
| `docs/SAFETY.md` | Every folder, service, and command the tool touches |
| `docs/STATIC_AUDIT.md` | Full pre-release static code audit |
| `docs/TEST_PLAN.md` | 29 test cases covering dry-run, VM real-mode, and safety |
| `docs/STUCK_UPDATE_LOOP_VALIDATION.md` | Proof-of-fix validation procedure for the target problem |
| `docs/RELEASE_CHECKLIST.md` | Pre-release checklist including VirusTotal scan |

---

### Not an official Microsoft tool

Cleanup Tool is an independent utility. It uses only documented, public Windows repair commands (`DISM`, `sfc`, `bitsadmin`, Windows services). It is not affiliated with, endorsed by, or certified by Microsoft.