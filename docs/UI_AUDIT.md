# Bicuist — UI Pattern Audit & Implementation Plan

**Date:** 2026-06-20  
**Build stamp:** 2026-06-20-bicuist-design-system  
**Rule:** This document is a spec only. No code changes until this plan is approved.

---

## 1. What Bicuist Should Be Classified As

| Classification | Decision | Reason |
|---|---|---|
| **Repair wizard** | ✅ YES | One task, linear steps, clear finish |
| Windows recovery assistant | ✅ YES | Guided, calm, "we help you fix this" tone |
| System utility | ✅ YES | Runs Windows-native repair commands |
| Dashboard | ❌ NO | Dashboards show many live metrics at once — wrong model |
| Antivirus screen | ❌ NO | No threat scanning, no shields, no red alert design |
| Admin panel | ❌ NO | Users are not sysadmins — avoid raw technical layouts |

**The correct mental model:**  
Bicuist = Windows Troubleshooter + Windows Setup Wizard, not Windows Defender or Task Manager.

The user is anxious. Their PC froze during an update. They want a calm tool that says "we know what happened, here is what we will do." One thing at a time.

---

## 2. Industry Reference Patterns Used

These are used for design inspiration only. No code, no assets, no templates were copied.

### Windows Troubleshooter (Control Panel / Settings)
- One sentence per screen explaining the problem being investigated.
- "Detecting problems…" → result → suggested fix → "Apply this fix" button.
- No raw command output visible unless the user asks.
- The back/forward model means the user never sees all 5 steps at once.

### Windows Setup / Installer Wizard
- Progress bar only during active work — not a static decoration.
- Title + single-sentence description at top of each screen.
- Large centered content area.
- Back / Next at bottom right. Cancel at bottom left.
- No sidebar. No multi-column layout.
- Step indicators are top-of-window, compact, not a giant sidebar.

### Microsoft Fluent Design principles (Windows 11 settings, OneDrive setup)
- White/very light backgrounds.
- Blue as a single accent color — used only for primary action.
- Rounded-corner cards for grouped content.
- Typography does the visual hierarchy work, not borders and boxes.
- Empty space is intentional — not a sign of a missing element.
- Warnings appear in context, not globally at the top of every screen.

### Progressive Disclosure pattern
- Show the minimum information needed to make the next decision.
- Hide technical details (log, raw commands, registry keys) unless the user opens them.
- The user should never feel overwhelmed or confused about what to do next.

---

## 3. The Five-Screen Structure

### Step 1 — Scan
**What the user sees:**
- Title: "Let's check your PC"
- Subtitle: "We'll look for signs of a stuck Windows Update. This takes a few seconds."
- Four mini status indicators (admin, last boot, free disk, WU service) — compact, not dominant.
- One primary button: "Start safe scan"
- Dry run checkbox below the button (small, not primary)
- While scanning: spinner/progress animation, "Checking Windows Update state…"
- After scan: "Scan complete. View your results →" — button replaces spinner.

**Primary action:** Start safe scan  
**Secondary actions:** Open log folder, Restart as Administrator (only if not admin)  
**Hidden:** All diagnostic detail, registry values, folder sizes, raw text  
**Must never appear:** Warning panels, red alerts, repair buttons, checklist

---

### Step 2 — Results
**What the user sees:**
- Title: "Here is what we found"
- Subtitle: one plain-English sentence summarising the scan (e.g. "Signs of a stuck update were detected.")
- 2–4 result cards, each with: title, one-sentence finding, confidence level
- Conditional warning panel — shown ONLY if evidence of BitLocker/TPM/disk/driver issue was detected
- Calm note: "Bicuist can clear the broken update state. It will not touch your personal files."
- Primary button: "Start repair →"
- Secondary button: "← Back"

**Primary action:** Start repair (disabled if not admin)  
**Secondary actions:** Back to scan, Open log  
**Hidden:** Raw scan output, registry dump, folder contents  
**Must never appear:** Full repair checklist, progress bar, command output, global warning text if no evidence

---

### Step 3 — Prepare (Confirmation + restore point)
**What the user sees:**
- Title: "Before we begin"
- Subtitle: "Bicuist will reset Windows Update temporary files and run built-in repair checks."
- Two-column card: "What we will do" / "What we will not do"
- Will do: stop WU services, rename cache folders, reset BITS, restart services, run DISM, run SFC
- Will not do: touch personal files, uninstall programs, disable antivirus, install software
- Creating restore point status (inline, not a separate screen)
- Primary button: "Continue →"
- Secondary button: "← Back" / "Cancel"

**Primary action:** Continue  
**Secondary actions:** Back, Cancel  
**Hidden:** Technical command syntax, service names, registry paths  
**Must never appear:** Repair progress, checklist with checkboxes yet, log output

---

### Step 4 — Repair (Active work)
**What the user sees:**
- Title: "Repair in progress"
- Subtitle: "Do not restart your PC. This may take several minutes."
- A clean step-by-step checklist: 8 rows, each showing Pending → Running → ✓ Completed / ✗ Failed
- One active step highlighted at a time
- Simple linear progress bar at the bottom of the checklist
- Log panel: collapsed by default, toggleable ("Show technical details ▼")
- No buttons during active repair (prevents double-start or premature cancel)
- Cancel only available with a confirmation dialog

**Primary action:** (none — repair is running)  
**Secondary actions:** Show/hide technical log, Cancel with confirmation  
**Hidden:** Full log text by default, raw DISM/SFC output  
**Must never appear:** Start scan button, Back button during active repair, results from previous step

---

### Step 5 — Restart / Outcome
**What the user sees:**
- Title: one of three outcomes (see below)
- Subtitle: plain-English next step for the user
- Outcome A (all steps completed): "Repair complete. Restart your PC, then check Windows Update."
- Outcome B (some steps failed): "Repair completed with some issues. Review the log before restarting."
- Outcome C (conditions outside scope): "Bicuist found a condition that needs a different repair path. No changes were made automatically."
- Restart recommendation card (not a button that forces restart — user chooses)
- "Open log folder" button
- "Exit" button
- "Start over" link (small, secondary)

**Primary action:** Open log folder or Exit  
**Secondary actions:** Start over  
**Hidden:** Raw log text (behind toggle), internal step details  
**Must never appear:** "100% fixed", "guaranteed", "antivirus", shield icons, repair buttons

---

## 4. Final Layout Pattern

```
┌──────────────────────────────────────────────────────────┐
│  HEADER (96px fixed)                                     │
│  [B]  Bicuist        Windows Update Loop Recovery        │
│  [build stamp — small, right side]                       │
├──────────────────────────────────────────────────────────┤
│  STEP BAR (72px fixed)                                   │
│  [1 Scan] ──── [2 Results] ──── [3 Prepare] ──── [4 Repair] ──── [5 Done] │
│  (centered, max-width 1000px, past steps filled blue)    │
├──────────────────────────────────────────────────────────┤
│  ADMIN BANNER (34px, hidden when admin)                  │
│  ⚠ Administrator permission required. [Restart as admin]│
├──────────────────────────────────────────────────────────┤
│  WIZARD CONTENT (fills remaining height)                 │
│  ┌────────────────────────────────────────────────────┐  │
│  │  CONTENT CARD (max-width 860px, centered)          │  │
│  │                                                    │  │
│  │  Step title (large)                                │  │
│  │  Step subtitle (medium, muted)                     │  │
│  │                                                    │  │
│  │  ┌─────────────────────────────────────────────┐  │  │
│  │  │  Step-specific content area                 │  │  │
│  │  │  (cards / checklist / status grid)          │  │  │
│  │  └─────────────────────────────────────────────┘  │  │
│  │                                                    │  │
│  │  ─────────────────────────────────────────────    │  │
│  │  [← Back]  [Cancel]            [Primary Action →] │  │
│  └────────────────────────────────────────────────────┘  │
├──────────────────────────────────────────────────────────┤
│  LOG TOGGLE BAR (34px fixed)                             │
│  ▶ Show technical details                                │
├──────────────────────────────────────────────────────────┤
│  LOG BODY (0px collapsed / 170px expanded)               │
│  [scrollable log text — monospaced, dark bg]             │
└──────────────────────────────────────────────────────────┘
```

### Key layout rules
- The header, step bar, admin banner, log toggle, and log body are **always the same across all 5 steps**.
- Only the **wizard content area** changes when navigating between steps.
- No sidebar. No split view. No multi-column permanent layout.
- The content card is centered with max-width. It never stretches full-screen width.
- The bottom action bar (`← Back` / `Primary Action →`) is **inside the content card**, not stuck to the window bottom. This keeps the card self-contained.
- The log is always collapsed on first open. The user expands it intentionally.

---

## 5. Visual Standard

### Color palette
| Role | Token | Value |
|---|---|---|
| Window background | `AppBackground` | #F3F3F3 |
| Header background | `HeaderBlue` | #0060C7 |
| Primary button / accent | `PrimaryBlue` | #0078D4 |
| Success indicator | `SuccessGreen` | #107C10 |
| Warning (conditional only) | `WarningAmber` | #C27428 |
| Error indicator | `DangerRed` | #D13438 |
| Card background | `CardWhite` | #FFFFFF |
| Primary text | `TextPrimary` | #1A1A1A |
| Muted text | `TextMuted` | #767676 |
| Border | `Border` | #E0E0E0 |

All of these already exist in `DesignTokens.cs`. No new colors needed.

### Typography rules
- **One large title** per screen. Not two.
- **One subtitle** per screen. Not a paragraph.
- Card titles are medium-bold. Card bodies are regular.
- Muted color for labels, dark color for values.
- No all-caps. No underline. No italic except for the calm note.

### Tone rules
- Every title is a sentence fragment: "Let's check your PC" not "System Diagnostic Scanner"
- Every subtitle answers "what will happen": "This takes a few seconds."
- Results are plain English: "Signs of a stuck update were found" not "RebootPending registry key detected"
- Buttons are verbs: "Start safe scan", "View results", "Continue", "Exit"

### What the design must never feel like
- ❌ An antivirus scan (red/orange dominant, threat counter, scanning animation with flame)
- ❌ A Windows admin tool (raw text tables, grey System dialog chrome, FixedSingle borders everywhere)
- ❌ A dashboard (multiple panels visible simultaneously, live counters, sidebar nav)
- ❌ A warning wall (amber/red panels visible before any evidence of a problem exists)

---

## 6. What to Remove from Current UI

| Current element | Problem | Decision |
|---|---|---|
| 4 mini status cards visible at all times on Step 1 | Causes cognitive load before scan. User doesn't know what "wuauserv: Running" means yet. | **Move inside the content card, shown only after scan completes.** |
| `lblCalmNote` as a permanent visible label | Calm note should appear in Step 2 near the repair button, not in Step 1. | **Move to Step 2 — between result cards and primary action.** |
| `pnlConditionalWarnings` rendered inside Step 2 card as a fixed-size Panel | Conditional warning takes space even when hidden, causing layout gaps. | **Replace with dynamic show/hide — no reserved space when hidden.** |
| `lblDiagToolCanFix` + `lblDiagNeedsManual` as separate always-present labels | Two competing guidance labels at once. | **Merge into single dynamic guidance label — one sentence, one label.** |
| Repair checklist (pnlStep4) has 8 rows all visible at once | "Everything visible at once" is the dashboard anti-pattern. | **Keep structure, but highlight only the active step. Past steps dim. Future steps greyed.** |
| Step 5 outcome card renders all three outcome cases simultaneously in code | Code clarity issue. | **Conditionally show only the matching outcome section.** |
| `btnAdminStep1` duplicates the admin banner button | Two "Restart as admin" buttons visible at same time. | **Remove from Step 1 body. Admin banner button is sufficient.** |
| `lblS2Sub` subtitle updates to raw detection text | Raw text like "RebootPending=True" leaks into UI subtitle. | **Map all detection findings to plain-English strings before displaying.** |
| Log toggle `pnlLogToggle` uses bottom-DockStyle | Can cause overlap on smaller windows. | **Keep in outerTbl row 4 — already correct. Verify row height is always 34px.** |

---

## 7. What to Keep

| Element | Why |
|---|---|
| `ScanState` enum (NotStarted / Scanning / Completed / Failed) | Correct scan lifecycle. All 4 states are needed. |
| `ApplyScanStateUI()` single source of truth | Prevents scan state bugs when navigating back. |
| `RunScanAsync()` as `async Task` (not `async void`) | Proper async lifecycle — no fire-and-forget. |
| `await Task.Delay(1)` before scan Task.Run | Ensures UI repaints before blocking work starts. |
| `_scanCompleted && _isAdmin` repair gate | Critical safety gate. Never remove. |
| Cached results on `btnViewResults` | Prevents double-scan on "View results". |
| `btnScanAgain` triggers new scan | User-controlled rescan. |
| `NavigateToStep(n)` → `ApplyScanStateUI()` at step 1 | Prevents stale "Scanning…" state on Back. |
| `DesignTokens.cs` (DT class) | All layout constants in one place. No magic numbers. |
| `outerTbl` 6-row TableLayoutPanel | Deterministic row heights — no DockStyle race conditions. |
| `MakeCentering(w)` max-width helper | Balanced layout at any window size. |
| `pnlLogToggle` + `pnlLogContent` collapsible log | Progressive disclosure — correct. |
| Safety gates in `RepairEngine` / `DiagnoseOnlyRunner` | Core product promise. Never touch. |
| `known-issues.json` architecture | Future KB matching without inventing data. |
| All 106 pre-VM tests | Test suite must remain green after any UI change. |

---

## 8. Implementation Plan (Spec Only — No Code Yet)

### Files to edit (in this order)
1. `src/CleanupTool/UI/DesignTokens.cs` — add `ContentCardW = 860` token; add `ActionBarH = 64` token
2. `src/CleanupTool/MainForm.Designer.cs` — restructure wizard content only (outer skeleton stays)
3. `src/CleanupTool/MainForm.cs` — update event handlers and state logic to match new layout

### Controls to remove
- `btnAdminStep1` (duplicate of admin banner button)
- `lblDiagToolCanFix` + `lblDiagNeedsManual` (merge into single `lblGuidance`)
- Reserved space for `pnlConditionalWarnings` when hidden

### Controls to add / rename
- `lblGuidance` — single dynamic guidance sentence on Step 2
- `pnlActionBar` — bottom action bar inside content card (Back / Cancel / Primary)
- `btnBack` — unified Back button (replaces per-step back buttons)
- `btnPrimary` — unified primary action button (text changes per step)

### Layout rows (outerTbl — unchanged)
```
Row 0: 96px  Header         (unchanged)
Row 1: 72px  Step bar       (unchanged)
Row 2: 34px  Admin banner   (unchanged, Visible=false when admin)
Row 3: 100%  Wizard content (wizard card centered inside this)
Row 4: 34px  Log toggle     (unchanged)
Row 5: 0/170 Log body       (unchanged)
```

### Content card structure (inside pnlWizard — Row 3)
```
pnlWizard (Dock=Fill, BackColor=AppBackground)
  └── contentCard (centered, width=860, AutoSize height, BackColor=CardWhite, border)
        ├── lblCardTitle    (DockTop, padding 24px sides, 20px top)
        ├── lblCardSubtitle (DockTop, padding 24px sides, 4px top)
        ├── pnlCardContent  (DockFill — step-specific content swaps here)
        └── pnlActionBar    (DockBottom, height=64)
              ├── btnBack   (left-docked, shown/hidden per step)
              ├── btnCancel (left-docked, shown only on Step 4)
              └── btnPrimary (right-docked, text changes per step)
```

### Step-specific content panels (swap inside pnlCardContent)
- `pnlStep1Content` — scan ready state + 4 mini cards (hidden until scan complete)
- `pnlScanningState` — spinner + status text (shown during scan)
- `pnlStep2Content` — result cards + conditional warning (only if evidence) + guidance label
- `pnlStep3Content` — "Will do / Will not do" two-column card
- `pnlStep4Content` — 8-step repair checklist + linear progress bar
- `pnlStep5Content` — outcome (one of 3 shown dynamically)

### Button behavior per step
| Step | btnBack | btnPrimary | btnCancel |
|---|---|---|---|
| 1 (scan ready) | Hidden | "Start safe scan" | Hidden |
| 1 (scanning) | Hidden | Hidden (spinner active) | Hidden |
| 1 (scan done) | Hidden | "View results →" | Hidden |
| 2 (results) | "← Back" | "Start repair →" (disabled if !admin) | Hidden |
| 3 (prepare) | "← Back" | "Continue →" | "Cancel" |
| 4 (repair active) | Hidden | Hidden | "Cancel" (with confirm dialog) |
| 5 (done) | Hidden | "Exit" | Hidden |

### Test cases to add to run-pre-vm-tests.ps1 (Test O — Layout V2)
- `O.ContentCard.NoPnlStep1Direct` — pnlCardContent is the swap zone, not pnlWizard directly
- `O.ActionBar.Unified` — pnlActionBar declared once, not per-step
- `O.Buttons.NoDuplicate` — btnAdminStep1 NOT declared in Designer.cs
- `O.Buttons.UnifiedBack` — btnBack declared once
- `O.Buttons.UnifiedPrimary` — btnPrimary declared once
- `O.Guidance.SingleLabel` — lblGuidance declared, not lblDiagToolCanFix + lblDiagNeedsManual
- `O.Tokens.ContentCardW` — DT.ContentCardW declared
- `O.Tokens.ActionBarH` — DT.ActionBarH declared

---

## 9. Recommended Final UI Layout (Text Form)

```
╔══════════════════════════════════════════════════════════╗
║  Header (blue, 96px)                                     ║
║  [B]  Bicuist    Windows Update Loop Recovery Utility    ║
║  [build: 2026-06-20-bicuist-design-system]               ║
╠══════════════════════════════════════════════════════════╣
║  Step bar (grey bg, 72px)                                ║
║  ①Scan ─── ②Results ─── ③Prepare ─── ④Repair ─── ⑤Done ║
╠══════════════════════════════════════════════════════════╣
║  Admin banner (amber, 34px, hidden when admin)           ║
║  ⚠ Needs administrator permission  [Restart as admin]   ║
╠══════════════════════════════════════════════════════════╣
║  Wizard area (light grey fill, flexible height)          ║
║                                                          ║
║    ╔══════════════════════════════════════════╗          ║
║    ║  Content card (white, 860px wide, center) ║          ║
║    ║                                           ║          ║
║    ║  Step title                               ║          ║
║    ║  Step subtitle                            ║          ║
║    ║                                           ║          ║
║    ║  ┌───────────────────────────────────┐   ║          ║
║    ║  │  Step content (cards/list/status) │   ║          ║
║    ║  └───────────────────────────────────┘   ║          ║
║    ║                                           ║          ║
║    ║  ─────────────────────────────────────   ║          ║
║    ║  [← Back] [Cancel]      [Primary →]      ║          ║
║    ╚══════════════════════════════════════════╝          ║
║                                                          ║
╠══════════════════════════════════════════════════════════╣
║  ▶ Show technical details                                ║
╠══════════════════════════════════════════════════════════╣
║  (log body — collapsed by default)                       ║
╚══════════════════════════════════════════════════════════╝
```

### Why this is the correct pattern
1. **Single content card** — the user's eye always knows where to look.
2. **Action bar inside the card** — Back/Primary are always at the same physical location relative to content. They don't jump around.
3. **Log always at the bottom of the window**, not inside the card — technical details are separated from the product UX.
4. **Admin banner is a system-level concern**, not a card-level concern — it lives between the step bar and the card, visible on all steps, collapsed to 0 when not needed.
5. **Step bar is compact** — it tells the user where they are without dominating the screen.
6. **Header is fixed** — brand and build stamp are always visible for support.

---

## 10. Final Answer

**Ready for implementation: YES**

**Why:**
- The pattern is clearly defined: repair wizard, single content card, unified action bar.
- Every screen has a defined title, content, primary action, and what must never appear.
- The controls to remove are named exactly (no ambiguity).
- The controls to add are named exactly (`pnlActionBar`, `btnBack`, `btnPrimary`, `lblGuidance`).
- The layout rows are unchanged (outerTbl stays — only Row 3 content changes).
- The tokens needed are named (`ContentCardW`, `ActionBarH`).
- All 106 existing tests must remain green.
- New Test O checks are defined.
- No external assets, no new packages, no third-party controls.
- DesignTokens.cs already provides all colors and spacing needed.
- The scan lifecycle (ScanState enum, ApplyScanStateUI, RunScanAsync, cached results) is preserved exactly.
- Implementation order is defined: DT → Designer → MainForm.

**Before implementing:** Get this plan approved. Then implement top-to-bottom in the order specified in Section 8.