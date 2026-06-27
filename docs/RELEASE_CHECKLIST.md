# Bicuist (CleanupTool.exe) — Release Checklist

Complete all items before publishing a release.

**Product naming:** UI brand is **Bicuist**; published binary is **CleanupTool.exe**; data lives under `%ProgramData%\CleanupTool\`. See `ProductMetadata.cs` for the single source of truth.

---

## Build

- [ ] Run `dotnet restore` — no errors
- [ ] Run `dotnet build` — no errors, no warnings
- [ ] Run publish command:
  ```powershell
  powershell -ExecutionPolicy Bypass -File scripts\publish-release.ps1
  ```
- [ ] Confirm `release\CleanupTool.exe` exists
- [ ] Confirm EXE is a single file (no DLL dependencies next to it)
- [ ] (Optional) Sign release with Authenticode:
  ```powershell
  $env:AuthenticodeCertThumbprint = 'YOUR_SHA1_THUMBPRINT'
  powershell -ExecutionPolicy Bypass -File scripts\publish-release.ps1 -Sign
  ```
- [ ] Set production activation public key via `BICUIST_ACTIVATION_PUBKEY` env var or `Activation:PublicKeyBase64` in secure deploy config (never commit the private key)

---

## Dry-run mode

- [ ] Launch app, enable "Dry run only" checkbox
- [ ] Click "Scan system" — confirm system info is populated
- [ ] Click "Start repair" — confirm confirmation dialog appears
- [ ] Confirm repair checklist steps show progress
- [ ] Confirm log shows "[DRY RUN]" prefix on all actions
- [ ] Confirm NO services were actually stopped
- [ ] Confirm NO folders were renamed
- [ ] Confirm NO DISM/SFC was run
- [ ] Confirm log file was saved to `C:\ProgramData\CleanupTool\Logs\`

---

## Real-mode testing (Windows VM recommended)

- [ ] Test on Windows 10 (21H2 or later)
- [ ] Test on Windows 11 (22H2 or later)
- [ ] Test WITHOUT admin — confirm "Start repair" is disabled
- [ ] Test "Restart as administrator" — confirm UAC prompt appears
- [ ] Test WITH admin — confirm all steps can run
- [ ] Confirm restore point is created in System Restore
- [ ] Confirm `SoftwareDistribution.old-cleanup-tool-[timestamp]` folder exists after repair
- [ ] Confirm `catroot2.old-cleanup-tool-[timestamp]` folder exists after repair
- [ ] Confirm services are running after repair
- [ ] Confirm DISM output appears in log
- [ ] Confirm SFC output appears in log
- [ ] Confirm final result message is correct

---

## Safety verification

- [ ] App does NOT disable Windows Defender
- [ ] App does NOT disable any antivirus
- [ ] App does NOT ask user to disable antivirus
- [ ] App does NOT delete personal files (Documents, Desktop, etc.)
- [ ] App does NOT uninstall any programs
- [ ] App does NOT create startup entries (check registry Run keys and Task Scheduler)
- [ ] App does NOT create background services
- [ ] App does NOT make network calls (verify with Wireshark or Process Monitor during run)
- [ ] App does NOT uninstall Windows updates automatically
- [ ] App does NOT pretend to be official Microsoft software

---

## Log verification

- [ ] Log file exists after scan
- [ ] Log file exists after repair
- [ ] Log contains start time
- [ ] Log contains end time
- [ ] Log contains Windows version
- [ ] Log contains OS build
- [ ] Log contains admin status
- [ ] Log contains free disk space
- [ ] Log contains detected update state
- [ ] Log contains every command run
- [ ] Log contains DISM output
- [ ] Log contains SFC output
- [ ] Log contains final result
- [ ] Log file is readable in Notepad

---

## Security scan

- [ ] Run local secrets scan: `powershell -ExecutionPolicy Bypass -File scripts\scan-secrets.ps1`
- [ ] Run vulnerable package audit: `dotnet list CleanupTool.sln package --vulnerable --include-transitive`
- [ ] CI SBOM artifact generated (CycloneDX job on pull requests)
- [ ] Record SHA-256 hash of final `CleanupTool.exe`:
  ```powershell
  Get-FileHash release\CleanupTool.exe -Algorithm SHA256
  ```
  Hash: `__________________________________________`

- [ ] Upload **the exact final EXE** to VirusTotal (https://www.virustotal.com)
- [ ] Record the exact VirusTotal report URL: `https://www.virustotal.com/gui/file/___`
- [ ] Review any detections — note that "HEUR" or behavior-based detections for folder renames are common false positives for system repair tools
- [ ] Do NOT publish if a reputable AV engine flags it with a specific malware family name (not heuristic)

---

## Final checklist before publishing

- [ ] README.md is accurate and up to date
- [ ] SAFETY.md is accurate and up to date
- [ ] STATIC_AUDIT.md has been reviewed against the final source
- [ ] STUCK_UPDATE_LOOP_VALIDATION.md validation has been completed (Method A on real VM)
- [ ] TEST_PLAN.md — all 29 tests passed on both Windows 10 and 11
- [ ] Version number matches `ProductMetadata.Version` (`0.1.0`)
- [ ] `AssemblyVersion` and `FileVersion` are `0.1.0.0`
- [ ] `Product` is `Bicuist` (see `CleanupTool.App.csproj`)
- [ ] `Description` is `Bicuist — Windows Update Loop Recovery Utility`
- [ ] EXE built with .NET 8 (`net8.0-windows`)
- [ ] SHA-256 hash is recorded
- [ ] VirusTotal report URL is recorded
- [ ] Website (if applicable) uses only the exact VirusTotal report URL — no made-up results
- [ ] No forbidden wording in UI or docs (no "guaranteed fixed", "100% fixed", "official Microsoft", "PC booster", "virus removal")

---

## Notes

_Add release notes, known issues, and test environment details here before each release._

Release date: ___________
Tested on: ___________
SHA-256: ___________
VirusTotal URL: ___________