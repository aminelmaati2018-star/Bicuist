# Agent instructions

Read **[docs/AGENT_HANDOFF.md](docs/AGENT_HANDOFF.md)** before making changes.

## Non-negotiable: testing on the user's real PC

**The user tests only by downloading from the website** — never by `dotnet run`, never by copying `release\payload` or `Programs\Bicuist` by hand.

**Every test on their PC must be safe to run repeatedly:**

- Allowed: `--diagnose-only` (read-only scan), `--headless-dry-run` (simulated repair, no system changes)
- Forbidden on their PC: `--vm-real-test`, real repair without VM snapshot, anything that stops services / renames folders / runs DISM or SFC

**After deploy, run:**

```powershell
powershell -ExecutionPolicy Bypass -File scripts/run-website-safe-test.ps1
```

Full CI gate (includes website safe test): `scripts/run-e2e-verification.ps1`

---

Quick facts:

- **Product:** Bicuist (UI) / `CleanupTool.exe` (binary)
- **Stack:** .NET 8 WinForms, 3-project split (Core → Infrastructure → App)
- **Branding:** `src/CleanupTool.Core/ProductMetadata.cs`
- **Dev release gate:** `scripts/run-pre-vm-tests.ps1` (140 checks, dev machine only)
- **Safety:** Diagnose-only scope must never register or use `IRepairEngine`

Build: `dotnet build CleanupTool.sln -c Release`  
Unit tests: `dotnet test CleanupTool.sln -c Release`
