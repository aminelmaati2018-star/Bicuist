# Agent Handoff — Bicuist / Cleanup Tool

**Read this first.** This document is the authoritative technical overview for any agent continuing work on this repository.

**Last updated:** 2026-06-21  
**Enterprise upgrade plan:** Complete (Phases 1–8). See [ENTERPRISE_UPGRADE_PLAN.md](./ENTERPRISE_UPGRADE_PLAN.md) for the original roadmap and deliverables.

---

## 1. What this product is

A **Windows desktop utility** (.NET 8 WinForms) that helps recover PCs stuck in a broken **Windows Update** state (e.g. forced restart from “Working on updates”, pending update loop).

**Repair flow (real mode):** restore point → stop WU services → rename `SoftwareDistribution` / `catroot2` → BITS reset → restart services → DISM → SFC → log.

**User-facing brand:** **Bicuist**  
**Published binary:** **`CleanupTool.exe`** (name kept for compatibility)  
**Data on disk:** `%ProgramData%\CleanupTool\` (logs, test JSON) and `%ProgramData%\Bicuist\license.json` (activation)

---

## 2. Branding — single source of truth

All naming must go through **`src/CleanupTool.Core/ProductMetadata.cs`**.

| Concept | Constant | Value |
|---------|----------|-------|
| UI title | `DisplayName` | `Bicuist` |
| CLI / legacy docs | `LegacyProductName` | `Cleanup Tool` |
| EXE / assembly file | `ExecutableBaseName` | `CleanupTool` |
| ProgramData root | `ProgramDataFolder` | `CleanupTool` |
| License folder | `LicenseDataFolder` | `Bicuist` |
| Build stamp (logs + JSON) | `BuildStamp` | `2026-06-20-bicuist-ui-screenshot-visual` |

**`AppInfo.cs`** is a thin alias over `ProductMetadata` for backward compatibility (`AppName`, `AppSubtitle`, `BuildStamp`). Pre-VM tests assert both.

**Do not** hardcode product strings in new code — use `ProductMetadata` or `AppInfo`.

---

## 3. Solution structure

```
CleanupTool.sln
├── src/CleanupTool.Core/              net8.0 class library
│   ├── Abstractions/                  IRepairEngine, ILogService, …
│   ├── Configuration/                 ApplicationOptions, ActivationOptions
│   ├── Models/                        DiagnosisResult, RepairStep, …
│   ├── ProductMetadata.cs             ← branding + paths
│   └── AppInfo.cs                     ← aliases ProductMetadata
│
├── src/CleanupTool.Infrastructure/    net8.0-windows
│   ├── Services/                      RepairEngine, DiagnosticAnalyzer, runners
│   ├── Logging/                       SessionFileLoggerProvider
│   └── DependencyInjection/           InfrastructureServiceExtensions
│
├── src/CleanupTool.App/               net8.0-windows WinExe → CleanupTool.exe
│   ├── Program.cs                     CLI entry + WinForms host
│   ├── MainForm*.cs + Views/          Wizard UI (MVP)
│   ├── Presentation/                  MainPresenter, step controllers
│   ├── Activation/                    IActivationService, ILicenseService
│   ├── Composition/                   ApplicationHost, AppServiceExtensions
│   ├── UI/DesignTokens.cs             DT.* visual tokens
│   └── appsettings.json
│
├── tests/CleanupTool.Tests.Unit/      75+ unit tests
└── tests/CleanupTool.Tests.Integration/  CLI exit-code tests
```

**Project references:** App → Infrastructure → Core. Tests → App/Infrastructure/Core as needed.

**Stale folder (ignore):** `src/CleanupTool/` may contain old monolith leftovers (`bin/`, `obj/`, old `MainForm.cs`). The live app is **`CleanupTool.App`**.

---

## 4. Architecture diagram

```
┌─────────────────────────────────────────────────────────────────┐
│  CleanupTool.App                                                │
│  Program.cs ──► ApplicationHost (Generic Host + DI)             │
│       │                                                         │
│       ├── ActivationForm (gate if !ILicenseService.IsActivated) │
│       └── MainForm implements IMainView                         │
│              └── MainPresenter                                    │
│                    ├── ScanStepController                       │
│                    ├── RepairStepController                     │
│                    └── ResultsStepController                    │
└───────────────────────────┬─────────────────────────────────────┘
                            │ uses interfaces
┌───────────────────────────▼─────────────────────────────────────┐
│  CleanupTool.Infrastructure                                     │
│  RepairEngine, DiagnosticAnalyzer, LogService, CommandRunner, … │
└───────────────────────────┬─────────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────────┐
│  CleanupTool.Core — models, options, abstractions               │
└─────────────────────────────────────────────────────────────────┘
```

### MVP (Phase 4)

- **`IMainView`** — WinForms surface contract (`MainForm` + `MainForm.View.cs`)
- **`MainPresenter`** — scan/repair/cancel/exit orchestration
- **`ScanStepController`** / **`RepairStepController`** — async workflows; depend on abstractions only
- **`Views/MainForm.Wizard.cs`** — navigation, Step 1 scan UI
- **`Views/MainForm.RepairProgress.cs`** — checklist + progress panels
- **`MainForm.cs`** — ~116 lines: ctor, wiring, event handlers

Presenter is constructed manually inside `MainForm` ctor (avoids circular DI: presenter needs view, view needs presenter).

---

## 5. Dependency injection

### UI host — `ApplicationHost.cs`

```csharp
Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        services.AddCleanupToolInfrastructure(ctx.Configuration, includeRepair: true);
        services.AddCleanupToolApp(ctx.Configuration);
    });
```

### Infrastructure — `InfrastructureServiceExtensions.cs`

Registers scan/diagnose/repair services. **Critical safety split:**

| Scope | Method | Repair services registered? |
|-------|--------|----------------------------|
| Full UI / dry-run / VM test | `includeRepair: true` | Yes |
| Diagnose-only CLI | `CreateDiagnoseScope()` → `includeRepair: false` | **No** |

**Never register `IRepairEngine` in the diagnose-only scope.** Unit tests and pre-VM Test C enforce this.

### App — `AppServiceExtensions.cs`

- `ActivationOptions` from config
- Named `HttpClient` `"activation"` for `IActivationService`
- `ILicenseService` (singleton), `IActivationService` (singleton)
- `MainForm`, `ActivationForm` (transient)

---

## 6. Entry points and CLI modes

**File:** `src/CleanupTool.App/Program.cs`

| Invocation | Behavior | Activation gate? |
|------------|----------|------------------|
| (no args) | WinForms wizard | Yes |
| `--diagnose-only` | Read-only scan + diagnosis JSON | No |
| `--headless-dry-run` | Automated dry-run; writes JSON result | No |
| `--vm-real-test --confirm-vm-snapshot` | Real repair in VM | No |
| Unknown `--flag` | Exit code **2**, no side effects | No |

Headless runners live in **`CleanupTool.Infrastructure/Services/`**:
- `DiagnoseOnlyRunner.cs`
- `HeadlessDryRunRunner.cs`
- `VmRealTestRunner.cs`

They use `InfrastructureServiceExtensions.CreateRepairScope()` or `CreateDiagnoseScope()` and shared helpers `JsonReportWriter`, `RunnerBase`.

---

## 7. Configuration

### `appsettings.json` (copied to output)

**`Application`** section → `ApplicationOptions`  
Defaults align with `ProductMetadata` paths:

- `LogDirectory` → `C:\ProgramData\CleanupTool\Logs`
- `TestResultsDirectory` → `C:\ProgramData\CleanupTool\TestResults`
- `RestorePointDescription` → `Bicuist Restore Point`
- Timeouts, Windows paths, `FolderRenameSuffix` = `old-cleanup-tool`

**`Activation`** section → `ActivationOptions`:

- `ServerBase` → `https://activate.bicuist.com`
- `SessionTimeoutMs`, `HttpTimeoutSeconds`
- `LicenseFolderName` / `LicenseFileName`

### Environment variables

| Variable | Purpose |
|----------|---------|
| `BICUIST_*` | Prefix for configuration overrides (headless scopes load env) |
| `BICUIST_ACTIVATION_PUBKEY` | Test-only override for ECDSA public key (never in production commits) |
| `AuthenticodeCertThumbprint` | Optional Authenticode signing at publish time |

---

## 8. Logging

- **`LogService`** implements `ILogService`; uses `ILogger<LogService>` + **`SessionFileLoggerProvider`**
- UI log panel subscribes via `ILogService.OnLogLine`
- Raw lines (banners, STEP, CMD) use direct file write for format compatibility with pre-VM log tests
- Session files: `C:\ProgramData\CleanupTool\Logs\cleanup-{timestamp}[_dryrun].log`

---

## 9. Activation (Phase 5)

**Gate:** `Program.cs` checks `ILicenseService.IsActivated()` before showing `MainForm`.

| Type | Role |
|------|------|
| `IActivationService` | HTTP session start, SSE listen, local QR generation |
| `ILicenseService` | PC fingerprint, license file R/W, ECDSA-P256 verify |
| `ActivationForm` | QR + SSE UI; saves signed license on `confirmed` |

**License path:** `%ProgramData%\Bicuist\license.json`  
**Production public key:** placeholder in `LicenseService` — set via `BICUIST_ACTIVATION_PUBKEY` or `Activation:PublicKeyBase64` at deploy time. **Never commit private keys.**

**Note:** Main repair flow makes **no network calls**. Only the activation gate contacts the activation server.

---

## 10. Safety contracts (do not break)

These are enforced by **`scripts/run-pre-vm-tests.ps1`** (140 checks) and unit tests.

1. **`DiagnoseOnlyRunner` must never** instantiate `RepairEngine`, `ServiceManager`, or `RestorePointService`, or call repair methods.
2. **`CreateDiagnoseScope()` must not** resolve `IRepairEngine` from DI.
3. **Headless dry-run:** all 8 step-coverage flags true; all 7 real-action safety flags false.
4. **Unknown CLI flags** → exit code 2, no output files.
5. **Diagnose-only logs** must say `DIAGNOSE ONLY`, not `REAL REPAIR`.
6. **No overclaim wording** in UI/docs (forbidden phrases tested in Test G).
7. **No SplitContainer** in wizard UI (layout uses `TableLayoutPanel`).

If you change diagnose-only or dry-run behavior, **always run** `scripts/run-pre-vm-tests.ps1`.

---

## 11. Testing

### User PC rule (non-negotiable)

**The user validates fixes only by downloading from https://bicuist.com/get** — not `dotnet run`, not manual copies from `release\`.

**On the user's real PC, tests must be safe to run every time:**

| Command | Safe on user PC? | What it does |
|---------|------------------|--------------|
| `--diagnose-only` | Yes | Read-only scan + diagnosis |
| `--headless-dry-run` | Yes | Simulated repair, no system changes |
| UI + "Start safe scan" | Yes | Read-only |
| Real repair / `--vm-real-test` | No | VM or explicit admin repair only |

**After every deploy, run:**

```powershell
powershell -ExecutionPolicy Bypass -File scripts/run-website-safe-test.ps1
```

Downloads the bootstrap from bicuist.com, runs diagnose-only + headless dry-run, asserts all safety flags.

Full gate (CI + website safe test): `scripts/run-e2e-verification.ps1`

### Unit — `tests/CleanupTool.Tests.Unit/` (75 tests)

Covers: `ProductMetadata`, `ApplicationOptions`, `ActivationOptions`, `DryRunSafetyTracker`, `EventLogHelper`, `JsonReportWriter`, DI scope safety, models, etc.

```powershell
dotnet test tests/CleanupTool.Tests.Unit/CleanupTool.Tests.Unit.csproj -c Release
```

### Integration — `tests/CleanupTool.Tests.Integration/` (3 tests)

Runs published `CleanupTool.dll` via `dotnet exec` for `--diagnose-only`, `--headless-dry-run`, unknown flag.

### Pre-VM suite — `scripts/run-pre-vm-tests.ps1` (140 tests)

**Release gate.** Static audits + live CLI runs. Must pass before copying EXE to a VM.

```powershell
powershell -ExecutionPolicy Bypass -File scripts/run-pre-vm-tests.ps1
```

**Important paths used by script:**

- Project: `src/CleanupTool.App/CleanupTool.App.csproj`
- Release EXE: `release/CleanupTool.exe`
- UI source scan: `Get-AppUiSource` helper aggregates `MainForm*.cs`, `Views/`, `Presentation/`

### CI — `.github/workflows/ci.yml`

On push/PR to `main`/`master`:

1. Secrets scan (`scripts/scan-secrets.ps1`)
2. Restore + build Release
3. Vulnerable package audit
4. `dotnet test` (full solution)
5. Pre-VM smoke suite
6. Separate **SBOM** job (CycloneDX → artifact)

---

## 12. Build, run, publish

### Prerequisites

- .NET SDK 8.x (`global.json` pins 8.0.4xx band)
- Windows (WinForms + WU repair targets Windows)

### Common commands

```powershell
# From repo root
dotnet restore CleanupTool.sln
dotnet build CleanupTool.sln -c Release

# Run UI (dev)
dotnet run --project src/CleanupTool.App/CleanupTool.App.csproj

# Headless modes
dotnet run --project src/CleanupTool.App/CleanupTool.App.csproj -- --diagnose-only
dotnet run --project src/CleanupTool.App/CleanupTool.App.csproj -- --headless-dry-run

# Full test pyramid
dotnet test CleanupTool.sln -c Release
powershell -ExecutionPolicy Bypass -File scripts/run-pre-vm-tests.ps1

# Publish release EXE
powershell -ExecutionPolicy Bypass -File scripts/publish-release.ps1

# Optional Authenticode sign
$env:AuthenticodeCertThumbprint = 'YOUR_SHA1'
powershell -ExecutionPolicy Bypass -File scripts/publish-release.ps1 -Sign
```

Output: **`release/CleanupTool.exe`** (self-contained single-file, win-x64).

---

## 13. Scripts reference

| Script | Purpose |
|--------|---------|
| `scripts/run-website-safe-test.ps1` | **User PC gate** — download from site, safe CLI only |
| `scripts/run-e2e-verification.ps1` | Full verification (CI + website safe test) |
| `scripts/run-pre-vm-tests.ps1` | **140-check dev gate** (not a substitute for website download test) |
| `scripts/run-headless-dryrun-test.ps1` | Standalone dry-run test + JSON parse |
| `scripts/publish-release.ps1` | Publish + optional sign + SHA-256 |
| `scripts/scan-secrets.ps1` | Lightweight secrets grep for CI |
| `scripts/run-vm-real-test.ps1` | VM real repair (needs snapshot flag file) |
| `scripts/verify-local-ui.ps1` | Local UI smoke |
| `scripts/get-warnings.ps1` | Build warning check |

All scripts should reference **`src/CleanupTool.App/CleanupTool.App.csproj`**, not the old monolith path.

---

## 14. Key files quick map

| Need to change… | Start here |
|-----------------|------------|
| Product name / paths | `ProductMetadata.cs` |
| Repair steps / DISM/SFC | `Infrastructure/Services/RepairEngine.cs` |
| Diagnosis logic | `Infrastructure/Services/DiagnosticAnalyzer.cs` |
| Diagnose-only CLI | `Infrastructure/Services/DiagnoseOnlyRunner.cs` |
| Dry-run JSON contract | `Core/Models/HeadlessDryRunResult.cs`, `HeadlessDryRunRunner.cs` |
| Wizard UI layout | `MainForm.Designer.cs`, `Views/` |
| Scan/repair orchestration | `Presentation/MainPresenter.cs`, `ScanStepController.cs` |
| Activation server API | `Activation/ActivationServiceImpl.cs` |
| License verify | `Activation/LicenseServiceImpl.cs` |
| DI registration | `InfrastructureServiceExtensions.cs`, `AppServiceExtensions.cs` |
| Timeouts / paths config | `appsettings.json`, `ApplicationOptions.cs` |
| Visual tokens | `UI/DesignTokens.cs` |
| Event log ID fix | `Infrastructure/Services/EventLogHelper.cs` |
| CI / security | `.github/workflows/ci.yml`, `scan-secrets.ps1` |

---

## 15. Code quality baseline (Phase 1)

- **`Directory.Build.props`:** `TreatWarningsAsErrors`, `AnalysisLevel=latest`
- **`.editorconfig`:** C# style
- **`global.json`:** SDK 8.x pin
- Warnings = errors; keep build at **0 warnings**

---

## 16. UI wizard (for context)

5-step wizard: Scan → Results → Prepare → Repair → Restart.

- **`ScanState` enum** in `MainForm.cs`: `NotStarted`, `Scanning`, `Completed`, `Failed`
- Step bar, conditional warnings, dry-run checkbox
- Repair gated: admin required + scan completed
- BitLocker/disk pre-repair dialogs in `RepairStepController`
- Technical log collapses on step navigation (prevents card clipping)

Designer builds most UI in **`MainForm.Designer.cs`** (~1400 lines). Business logic is **not** there.

---

## 17. Release checklist

See **`docs/RELEASE_CHECKLIST.md`** — includes VirusTotal upload, SHA-256 recording, signing, activation key deployment, and manual VM validation steps.

---

## 18. Pitfalls for the next agent

1. **Do not** re-merge Infrastructure into App or bypass DI scopes for diagnose-only.
2. **Do not** rename `CleanupTool.exe` or `%ProgramData%\CleanupTool\` without updating pre-VM tests and user docs.
3. **Do not** put repair service registration in `CreateDiagnoseScope`.
4. **Do not** commit real activation keys or API secrets.
5. When moving UI code, update **`Get-AppUiSource`** in pre-VM script if tests grep for moved strings.
6. **`AppInfo` vs `ProductMetadata`:** change branding in `ProductMetadata` only; keep `AppInfo` as alias.
7. After structural changes, run **full** pre-VM suite — many tests are static source audits.
8. Old docs may still say “Cleanup Tool” in prose; technical paths and commands should match **`CleanupTool.App`** and **`ProductMetadata`**. Stale `src\CleanupTool\CleanupTool.csproj` references in docs were corrected as of 2026-06-21.

---

## 19. Related documentation

| Document | Contents |
|----------|----------|
| [README.md](./README.md) | User-facing product description |
| [ENTERPRISE_UPGRADE_PLAN.md](./ENTERPRISE_UPGRADE_PLAN.md) | Completed upgrade phases 1–8 |
| [RELEASE_CHECKLIST.md](./RELEASE_CHECKLIST.md) | Pre-publish steps, VirusTotal, signing |
| [SAFETY.md](./SAFETY.md) | Safety rules for users |
| [VM_REAL_MODE_TESTING.md](./VM_REAL_MODE_TESTING.md) | VM test procedure |
| [HEADLESS_DRY_RUN_TESTING.md](./HEADLESS_DRY_RUN_TESTING.md) | Dry-run JSON contract |

---

## 20. Current metrics (post-upgrade)

| Metric | Value |
|--------|-------|
| Solution projects | 5 (Core, Infrastructure, App, 2 test) |
| Unit tests | 75 |
| Integration tests | 3 |
| Pre-VM checks | 140 |
| `MainForm.cs` lines | ~116 |
| Build warnings | 0 (enforced as errors) |
| CI | GitHub Actions on PR/push |
| Enterprise plan | **Complete** |

---

*End of handoff. When in doubt, run the pre-VM suite and read `ProductMetadata.cs`.*
