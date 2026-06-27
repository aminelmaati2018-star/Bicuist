# Enterprise Upgrade Plan — Bicuist / Cleanup Tool

> **Agent note:** The upgrade is **complete**. For day-to-day development, read **[AGENT_HANDOFF.md](./AGENT_HANDOFF.md)** first; this file records the original plan and deliverables.

**Status:** Complete (Phases 1–8)  
**Last updated:** 2026-06-21

This document is the authoritative upgrade roadmap. Implementation must follow these phases in order without skipping or reordering.

---

## Phase 0 — Foundation (completed)

| Item | Status |
|------|--------|
| `EventLogEntry.EventID` → `InstanceId` via `EventLogHelper` | Done |
| Basic DI (`ApplicationHost` + interfaces) | Done |
| `ApplicationOptions` (hardcoded defaults) | Done |
| Pre-VM tests 139/139 | Done |

---

## Phase 1 — Code quality baseline (1–2 days)

**Goal:** Enforce cleanliness automatically.

| # | Change | Deliverable |
|---|--------|-------------|
| 1.1 | `Directory.Build.props`: `TreatWarningsAsErrors`, `AnalysisLevel=latest`, `EnforceCodeStyleInBuild` | Warnings cannot regress |
| 1.2 | `.editorconfig` — C# naming, indentation, file-scoped namespaces | Consistent style |
| 1.3 | Strict nullable — fix all NRT warnings | Fewer null crashes |
| 1.4 | `global.json` pinning SDK 8.x | Reproducible builds |
| 1.5 | Consolidate `JsonReportWriter`, `RunnerBase` | No duplicate runner code |

---

## Phase 2 — Solution structure split (2–3 days)

**Goal:** Separate concerns like a production codebase.

| # | Project | Contents |
|---|---------|----------|
| 2.1 | `CleanupTool.Core` | Models, Abstractions, Configuration, AppInfo |
| 2.2 | `CleanupTool.Infrastructure` | Services (repair, scan, diagnose, event log) |
| 2.3 | `CleanupTool.App` | WinForms UI, Program, Activation, UI tokens |
| 2.4 | Update `CleanupTool.sln` | App → Infrastructure → Core |

**Deliverable:** UI has zero direct `Process.Start` / registry calls.

---

## Phase 3 — Configuration & logging (1–2 days)

| # | Change |
|---|--------|
| 3.1 | `appsettings.json` + `appsettings.Development.json` |
| 3.2 | Bind `ApplicationOptions` from JSON + env vars |
| 3.3 | `ILogger<T>` + custom `FileLogProvider` |
| 3.4 | UI log panel as `ILogger` sink |

---

## Phase 4 — UI architecture (3–5 days)

| # | Change |
|---|--------|
| 4.1 | MVP: `IMainPresenter` / `MainViewModel` |
| 4.2 | Step controllers: Scan, Repair, Results |
| 4.3 | Move Designer builders to `Views/` |
| 4.4 | ViewModel depends on interfaces only |
| 4.5 | Async throughout UI paths |

**Deliverable:** `MainForm.cs` under ~300 lines.

---

## Phase 5 — Activation enterprise pattern (1–2 days)

| # | Change |
|---|--------|
| 5.1 | `IActivationService`, `ILicenseService` |
| 5.2 | `ActivationOptions` in appsettings |
| 5.3 | `IHttpClientFactory` |
| 5.4 | Optional `CleanupTool.Activation` project |

---

## Phase 6 — Proper test pyramid (3–4 days)

| # | Project | Tests |
|---|---------|-------|
| 6.1 | `CleanupTool.Tests.Unit` | Analyzer, engine dry-run, EventLogHelper, license |
| 6.2 | `CleanupTool.Tests.Integration` | CLI modes exit codes |
| 6.3 | Keep `scripts/run-pre-vm-tests.ps1` | Release gate |
| 6.4 | GitHub Actions / Azure Pipelines | CI on every PR |

**Deliverable:** 50+ unit tests; CI green.

---

## Phase 7 — Branding & product consistency (1 day)

| # | Change |
|---|--------|
| 7.1 | Final name: Bicuist or Cleanup Tool |
| 7.2 | Align assembly, docs, log paths, ProgramData folder |
| 7.3 | Single `ProductMetadata` source |
| 7.4 | Update pre-VM test assertions |

---

## Phase 8 — Security & release hardening (1–2 days)

| # | Change |
|---|--------|
| 8.1 | Authenticode signing |
| 8.2 | Production activation public key |
| 8.3 | Secrets scan in CI |
| 8.4 | SBOM / vulnerability audit |
| 8.5 | VirusTotal in release checklist |

---

## Priority order

```
Phase 1 → Phase 2 → Phase 3 → Phase 6 → Phase 4 → Phase 5 → Phase 7 → Phase 8
```

---

## Target metrics

| Metric | Before | Target |
|--------|--------|--------|
| Projects | 1 | 4–5 |
| Unit tests | 0 | 50+ |
| MainForm.cs lines | ~1,020 | <300 |
| Build warnings | 0 | 0 (errors enforced) |
| Hardcoded paths | In code | appsettings only |
| Static services | Activation | All DI |
| CI | None | Every PR |
