# Cleanup Tool - VM Real-Mode Testing

**Version:** 0.1.0

---

## Purpose

This test proves the real repair path runs correctly inside a controlled Windows VM snapshot.

The headless dry-run test proves dry-run safety. It does NOT prove that real repair actions work. This test fills that gap by running the REAL repair engine in a Windows VM where:
- A snapshot was taken before the test
- The VM can be restored if anything goes wrong
- No risk to the main PC

---

## WARNING

```
NEVER RUN VM REAL-MODE TESTING ON YOUR MAIN PC.

This mode:
  - Stops Windows Update services
  - Renames SoftwareDistribution and catroot2 folders
  - Runs DISM /Online /Cleanup-Image /RestoreHealth
  - Runs SFC /scannow
  - Creates a System Restore point

ALL of these are real, permanent system changes until the VM snapshot is restored.
```

---

## Two safety guards

The VM real-mode test has two independent safety guards. Both must be satisfied before any repair begins:

**Guard 1 — Command-line flag:**
```
--vm-real-test --confirm-vm-snapshot
```
If `--confirm-vm-snapshot` is missing, the runner aborts immediately with:
```
VM real-mode test requires a Windows VM snapshot.
This command must not be run on a main PC.
```

**Guard 2 — Confirmation file on disk:**
```
C:\ProgramData\CleanupTool\VM_TEST_CONFIRMED.txt
```
If this file does not exist, the runner aborts immediately with:
```
VM test confirmation file missing.
Create this file only inside a Windows VM after taking a snapshot.
```

The tester must create this file manually inside the VM. The script does NOT create it automatically.

**Guard 3 — Administrator required:**
The runner checks for administrator privileges and aborts if not elevated.

---

## Requirements

Before running:

- [ ] Windows 10 (21H2 or later) or Windows 11 (22H2 or later) VM
- [ ] VM hypervisor with snapshot capability (VMware, VirtualBox, Hyper-V, or similar)
- [ ] Snapshot taken **before** the test (so you can restore)
- [ ] .NET 8 SDK installed inside the VM, OR use the published self-contained EXE
- [ ] Administrator account inside the VM
- [ ] Microsoft Defender enabled (do not disable)
- [ ] Confirmation file created inside the VM (see Step 4 below)
- [ ] Internet access inside the VM (DISM may need Windows Update as source)
- [ ] At least 20 GB free disk space (DISM can use significant space)

---

## Step-by-step procedure

### Step 1: Create Windows VM

Install a clean Windows 10 or Windows 11 VM using your hypervisor of choice.

Let Windows install all updates and reach a stable state.

### Step 2: Install .NET 8 SDK or use published EXE

**Option A (recommended for source testing):** Install .NET 8 SDK inside the VM:
```
winget install Microsoft.DotNet.SDK.8
```

**Option B (for release validation):** Use the published self-contained EXE:
```powershell
dotnet publish src\CleanupTool.App\CleanupTool.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o release
```
Copy `release\CleanupTool.exe` into the VM. The published EXE includes the .NET runtime — no SDK needed.

### Step 3: Copy project into VM

Copy the entire `CleanupTool` folder into the VM, or copy just the published EXE.

If using source, copy the full project including `scripts\`.

### Step 4: Take VM snapshot

**Take the snapshot NOW — before any test actions.**

In your hypervisor, create a snapshot named `Before-VM-Real-Test`.

You can restore to this snapshot at any time if something goes wrong.

### Step 5: Create the confirmation file

Inside the VM, open PowerShell (any privilege level) and run:

```powershell
New-Item -Path "C:\ProgramData\CleanupTool" -ItemType Directory -Force
New-Item -Path "C:\ProgramData\CleanupTool\VM_TEST_CONFIRMED.txt" -Force
```

The file content does not matter — only its existence is checked.

This file signals that you acknowledged the VM requirement. It must NOT exist on the main PC.

### Step 6: Open PowerShell as Administrator

Inside the VM, right-click PowerShell and select **Run as Administrator**.

### Step 7: Run the VM real-mode test

**If using source (with .NET 8 SDK inside the VM):**
```powershell
cd C:\path\to\CleanupTool
.\scripts\run-vm-real-test.ps1
```

The script will:
1. Print a large red warning
2. Check admin status
3. Check for the confirmation file
4. Ask you to type `YES` to confirm
5. Build the project
6. Run the real repair engine
7. Print a full summary with before/after state

**If using published EXE:**
```powershell
# Create results folder
New-Item -Path "C:\ProgramData\CleanupTool\TestResults" -ItemType Directory -Force

# Run real repair
CleanupTool.exe --vm-real-test --confirm-vm-snapshot
```

### Step 8: Wait for repair to complete

The full repair sequence takes time:
- Services stop/start: < 1 minute
- Folder renames: < 1 minute
- DISM: **10-20 minutes** (depends on system state and internet speed)
- SFC: **5-15 minutes**

Do not interrupt. Let the process finish completely.

### Step 9: Review the result

After the test completes, check:

1. **JSON result file:** `C:\ProgramData\CleanupTool\TestResults\vm-real-result-[timestamp].json`
2. **Log file:** `C:\ProgramData\CleanupTool\Logs\cleanup-[timestamp].log`

Verify the JSON shows `passed: true` and all 8 repair steps were attempted.

Key after-snapshot checks:
- `wuauservStatus` should be `Running`
- `softwareDistributionBackupExists` should be `true`
- `catroot2BackupExists` should be `true`

### Step 10: Restart the VM

Restart the VM (normal restart, not snapshot restore).

### Step 11: Check Windows Update after restart

After restarting, open **Settings → Windows Update** and click **Check for updates**.

Record:
- [ ] PC booted to desktop (not update screen)
- [ ] Windows Update successfully checked for updates
- [ ] Windows Update shows normal state (not stuck/looping)

This is the key proof that the repair resolved the broken update state.

### Step 12: Record and save

Save from the VM:
- JSON result file
- Log file
- Screenshot of Windows Update after restart

Fill in `docs/STUCK_UPDATE_LOOP_VALIDATION.md` with the actual results.

### Step 13: Restore snapshot if needed

If you want to run the test again or test a different scenario, restore the `Before-VM-Real-Test` snapshot in your hypervisor.

---

## What the VM test proves (Level 1)

A passing VM real-mode test at Level 1 proves:

| Claim | What proves it |
|-------|---------------|
| Services can be stopped | `servicesStopAttempted: true` + log confirms no error |
| SoftwareDistribution was renamed | `softwareDistributionBackupExists: true` in after snapshot |
| catroot2 was renamed | `catroot2BackupExists: true` in after snapshot |
| BITS reset ran | `bitsResetAttempted: true` |
| Services restarted | `servicesRestartAttempted: true` + wuauserv Running in after snapshot |
| DISM ran | `dismAttempted: true` + DISM output in log |
| SFC ran | `sfcAttempted: true` + SFC output in log |
| Log file created | log file exists |

Level 1 does NOT prove the tool fixes a stuck update loop. For that, see Level 2 below.

---

## Level 2: Stuck update loop validation

See `docs/STUCK_UPDATE_LOOP_VALIDATION.md` for the full procedure.

Level 2 requires:
1. Creating a stuck update state inside the VM (real interrupted update OR simulated)
2. Running the real repair
3. Restarting the VM
4. Confirming Windows Update works after restart

Only after Level 2 can the claim "resolves the stuck update loop" be made with evidence.

---

## What the VM test does NOT prove

- That the tool fixes any specific Windows Update bug
- That DISM/SFC found and repaired corruption
- That the stuck loop will resolve in every case
- That the tool works for all Windows versions

These are documented honestly in the product description and `SAFETY.md`.

---

## Saving results for release

Before release, the following must be saved and reviewed:

- [ ] VM real-mode test JSON — Windows 10
- [ ] VM real-mode test JSON — Windows 11
- [ ] VM real-mode test log — Windows 10
- [ ] VM real-mode test log — Windows 11
- [ ] Windows Update screenshot after restart — Windows 10
- [ ] Windows Update screenshot after restart — Windows 11
- [ ] Level 2 validation result (STUCK_UPDATE_LOOP_VALIDATION.md)