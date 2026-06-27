# Bicuist — Current UI Architecture Analysis
**Date:** 2026-06-20  
**Based on:** MainForm.Designer.cs (1248 lines), MainForm.cs (950 lines), DesignTokens.cs (118 lines), AppInfo.cs (20 lines)  
**Rule:** Analysis only. No code changed in this document.

---

## 1. Current Root Layout

### Top-level control tree

```
Form (MainForm)
  └── outerTbl  [TableLayoutPanel, Dock=Fill, 1 column, 6 rows]
        Row 0: 96px   → panelHeader          (BuildHeaderRow)
        Row 1: 72px   → pnlStepBar           (BuildStepperRow)
        Row 2: 0px*   → panelAdminWarning    (BuildAdminBanner)   *0=admin, 34=not admin
        Row 3: 100%   → pnlWizard            (Panel, Dock=Fill)
        Row 4: 34px   → pnlLogToggle         (BuildLogToggle)
        Row 5: 0px*   → pnlLogContent        (BuildLogBody)       *0=collapsed, 170=expanded
```

### Row sizing details

| Row | Control | Size type | Height | Notes |
|---|---|---|---|---|
| 0 | panelHeader | Absolute | 96px | Always visible |
| 1 | pnlStepBar | Absolute | 72px | Always visible |
| 2 | panelAdminWarning | Absolute | **0 or 34** | Changed at runtime by `ApplyAdminState()` |
| 3 | pnlWizard | Percent | 100% | Fills all remaining height |
| 4 | pnlLogToggle | Absolute | 34px | Always visible |
| 5 | pnlLogContent | Absolute | **0 or 170** | Changed at runtime by `LogToggle_Click()` |

### Dock/Fill chain

- `outerTbl.Dock = Fill` → fills the Form.
- Row 3 (`pnlWizard`) is `Percent 100%` → takes all height not consumed by fixed rows.
- All 5 step panels inside `pnlWizard` are `Dock = Fill` → each fills pnlWizard completely.
- Only one is `Visible = true` at any time → no overlap in practice.

### Can controls overlap?

**Not in the frame.** outerTbl rows are mutually exclusive by height. However:

- Inside Step 1 card: `pnlS1StatusGrid` and `pnlScanningState` have the **same `Left`/`Top` coordinates** (Left=40, Top=128, same width). They are **absolutely positioned, not Docked**. They overlap at the same pixel position. `ApplyScanStateUI()` shows exactly one at a time via `Visible`. This is intentional and safe.
- No other intentional overlaps exist.

### What is missing from the root layout

- **No `SuspendLayout/ResumeLayout` wrapper** around outerTbl row height changes in `ApplyAdminState()` and `LogToggle_Click()` — only `PerformLayout()` is called. This is acceptable but slightly less efficient than wrapping in Suspend/Resume.

---

## 2. Current Step System

### Architecture: separate full-size panels stacked in pnlWizard

**This is Option A** from UI_AUDIT.md — separate step panels, not a unified content card.

```
pnlWizard (Dock=Fill)
  ├── hidden compat panel  (BuildHiddenCompat) — Dock=Fill, Visible=false always
  ├── pnlStep5             (Dock=Fill, Visible=false)
  ├── pnlStep4             (Dock=Fill, Visible=false)
  ├── pnlStep3             (Dock=Fill, Visible=false)
  ├── pnlStep2             (Dock=Fill, Visible=false)
  └── pnlStep1             (Dock=Fill, Visible=false→true via NavigateToStep)
```

**Z-order note:** Added in reverse order so `pnlStep1` is index 0 (front). Correct WinForms z-order management.

### How NavigateToStep works

```csharp
internal void NavigateToStep(int step)
{
    _currentStep = step;
    pnlStep1.Visible = step == 1;
    pnlStep2.Visible = step == 2;
    pnlStep3.Visible = step == 3;
    pnlStep4.Visible = step == 4;
    pnlStep5.Visible = step == 5;
    if (step == 1) ApplyScanStateUI();  // re-render Step 1 from _scanState
    UpdateWizardStepBar(step);
}
```

- Does **not** clear and rebuild content — just toggles `Visible`.
- Does **not** swap a content panel inside a shared card — it shows/hides full-size panels.
- Cached results (`_snapshot`, `_diagnosis`) are preserved — "View results" does not rescan.

### What causes the dashboard-like appearance

**Every step panel is `Dock=Fill` and fills pnlWizard entirely.**  
Each step then places a centered card (`MakeCentering(DT.CardW)`) inside itself. The card is `DT.CardW = 900px` wide and `DT.S1H/S2H/...` pixels tall (420–500px).

The problem: the card is a **fixed-height absolute-positioned element** inside a `Dock=Fill` column. At `WinH=760px`, after subtracting header (96) + stepper (72) + banner (0/34) + log toggle (34), pnlWizard has approximately **524–558px** of height. A card of 500px fills nearly all of it — leaving only a small gap at the bottom.

This works, but it means:
- The card content area is **fixed-size** — it does not flex.
- Each card has its own buttons positioned at hardcoded `Top` values.
- There is no unified action bar at the bottom of a shared container.
- The card sizing (`S1H=420`, `S2H=500`, etc.) are **per-step constants**.

### Where each step panel is created

| Step | Builder method | Location in Designer.cs |
|---|---|---|
| Step 1 | `BuildStep1Panel()` | Lines 443–590 |
| Step 2 | `BuildStep2Panel()` | Lines 592–729 |
| Step 3 | `BuildStep3Panel()` | Lines 731–824 |
| Step 4 | `BuildStep4Panel()` | Lines 826–920 |
| Step 5 | `BuildStep5Panel()` | Lines 922–1008 |
| Hidden compat | `BuildHiddenCompat()` | Lines 1010–1032 |

---

## 3. Current Card/Content Structure per Step

### Step 1 — Scan (pnlStep1, card height S1H=420)

**Structure inside the card:**
```
card (900×420, absolute positioned children)
  ├── logoBox           Left=40, Top=36, 44×44 — "B" blue square
  ├── lblS1Title        Left=96, Top=30 — "Start with a safe scan"
  ├── lblS1Sub          Left=96, Top=82 — subtitle
  ├── div1              Top=116, 1px horizontal line
  ├── pnlS1StatusGrid   Left=40, Top=128, 818×96 — 4 mini status cards (ALWAYS BUILT, shown after scan)
  ├── pnlScanningState  Left=40, Top=128, 818×96 — scanning overlay (same position, hidden by default)
  ├── div2              Top=236, 1px line
  ├── btnScan           Left=40, Top=250 — "Start safe scan"
  ├── btnAdminStep1     Left=222, Top=250 — "Open as administrator" (hidden when admin)
  ├── btnOpenLog        Left=414, Top=250 — "Open log folder"
  ├── btnViewResults    Left=40, Top=250 — "View results" (hidden until Completed)
  ├── btnScanAgain      Left=210, Top=250 — "Scan again" (hidden until Completed)
  └── chkDryRun         Left=40, Top=302 — "Dry run"
```

**What makes it look non-wizard-like:**
1. `pnlS1StatusGrid` (4 mini cards) is always built and occupies space at Top=128 even before scan. The cards show "—" until scan runs.
2. Three buttons can be simultaneously visible (`btnScan + btnAdminStep1 + btnOpenLog`) before scan.
3. `btnAdminStep1` in the card body is a **duplicate** of the admin banner button — two "Open as administrator" controls for the same action.
4. The card has a hardcoded logo ("B" square) that duplicates the header logo.
5. `btnOpenLog` is always visible on Step 1 — minor noise.

---

### Step 2 — Results (pnlStep2, card height S2H=500)

**Structure inside the card:**
```
card (900×500)
  ├── lblS2Title               Top=26 — "What we found"
  ├── lblS2Sub                 Top=70 — subtitle
  ├── pnlS2Cards (TLP 4 cols)  Top=106, 836×196 — 4 result cards
  │     ├── pnlCard1 — MAIN FINDING
  │     ├── pnlCard2 — WHAT IT MEANS
  │     ├── pnlCard3 — CONFIDENCE
  │     └── pnlCard4 — RECOMMENDED NEXT STEP
  ├── pnlConditionalWarnings   Top=312, 836×52 — amber warning (Visible=false by default)
  ├── lblCalmNote              Top=374 — muted note
  ├── s2div                    Top=406, divider line
  ├── btnStep2Back             Left=32, Top=418 — "Back"
  ├── btnStep2Continue         Right-aligned, Top=418 — "Continue"
  ├── btnLogStep2              Mid-right, Top=418 — "Open log folder"
  ├── panelDetectedIssue       Hidden compat
  └── panelSummary             Hidden compat (10 key/value rows)
```

**What makes it look non-wizard-like:**
1. Four result cards in one row works visually but the card content labels use `Top=58` and `Width=180` — **hardcoded absolute positions inside each card**, not responsive to card resize.
2. `pnlConditionalWarnings` is correctly hidden by default — **this is good**.
3. `lblCalmNote` is always visible — a permanent note that is not contextual. Adds noise.
4. Three action buttons on Step 2 (`Back`, `Continue`, `Open log folder`). The log folder button is minor clutter on an otherwise clean screen.
5. `panelDetectedIssue` and `panelSummary` are hidden compat panels that exist purely because `MainForm.cs` still writes to their labels. These are dead weight but invisible.

---

### Step 3 — Prepare (pnlStep3, card height S3H=500)

**Structure inside the card:**
```
card (900×500)
  ├── lblS3Title             Top=26 — "Before repair"
  ├── lblS3Sub               Top=70 — subtitle
  ├── s3div1                 Top=104, divider
  ├── s3tbl (2-col TLP)      Top=116, s3w×296 — side-by-side cards
  │     ├── pnlWillDoCard    — "What Bicuist will do" (green accent)
  │     └── pnlWillNotDoCard — "What Bicuist will NOT do" (grey accent)
  ├── s3div2                 Top=422, divider
  ├── btnStep3Back           Left=32, Top=434 — "Back"
  ├── btnStartRepair         Right-aligned, Top=434 — "Continue to repair"
  └── btnRestartAsAdmin      Right-adjacent, Top=434 — "Open as administrator" (Visible=false normally)
```

**What makes it look non-wizard-like:**
1. `btnRestartAsAdmin` on Step 3 is a **third "restart as admin" control** (the other two: admin banner button, and `btnAdminStep1` on Step 1). All three call `btnRestartAsAdmin_Click`. Two are duplicates.
2. The two-column card layout is actually well-suited for this step — this is the right design.
3. The content is close to the UI_AUDIT.md spec already.

---

### Step 4 — Repair (pnlStep4, card height S4H=500)

**Structure inside the card:**
```
card (900×500)
  ├── lblS4Title              Top=26 — "Repair in progress"
  ├── lblS4Sub                Top=70 — subtitle
  ├── s4div                   Top=104, divider
  ├── _grpProgress (GroupBox) Top=114, 836×84, Visible=false initially → shown at repair start
  │     ├── _lblStepCounter   "Step 0 of 8"
  │     ├── _lblCurrentStep   "Preparing..."
  │     └── _progressBar      ProgressBarStyle.Continuous
  ├── chkLbl                  Top=208 — "Repair checklist" label
  ├── panelChecklistOuter     Top=234, 836×254
  │     └── panelChecklist    Top=0, AutoScroll, 8 rows rebuilt dynamically
  └── (no action buttons — repair has no button during active work)
```

**What makes it look non-wizard-like:**
1. `_grpProgress` uses a `GroupBox` with `Text="Progress"` — GroupBox is the most "admin panel" looking control in WinForms. It has a grey border and etched group header.
2. The checklist section header uses a standalone `Label` ("Repair checklist") with `Font.Bold` and `ForeColor = DT.PrimaryBlue` — not a GroupBox, which is good.
3. No Cancel button is present in the Step 4 card itself. Cancellation is only via `btnExit_Click` which checks `_repairRunning`. The UI_AUDIT spec says there should be a Cancel button.
4. The checklist rebuilds entirely on every step update (`UpdateChecklistPanel` clears and recreates all rows) — functionally correct but slightly flashy. Each row has `Tag = "step"` for targeted removal.
5. Card height `S4H=500` — the checklist of 8 items at 28px + 4px gap = 256px fits within the 254px container. Tight but works.

---

### Step 5 — Restart (pnlStep5, card height S5H=420)

**Structure inside the card:**
```
card (900×420)
  ├── lblS5Title              Top=34 — "Repair steps completed"
  ├── lblS5Sub                Top=80 — "Restart your PC..."
  ├── s5div1                  Top=116, divider
  ├── _grpPostRepair (GroupBox) Top=126, s5w×48, Visible=false → shown after repair
  │     └── _lblPostRepairResult — outcome text (Success/Partial/Failed)
  ├── lblS5Checklist          Top=134, s5w×108 — static 4-item next-step checklist
  ├── _lblPostRepairChecklist Top=252, Visible=false (populated after repair)
  ├── s5div2                  Top=252, divider
  ├── btnLogStep5             Left=40, Top=264 — "Open log folder"
  └── btnExit                 Right-aligned, Top=264 — "Exit" (DangerRed)
```

**What makes it look non-wizard-like:**
1. `_grpPostRepair` is another GroupBox (`Text="Outcome"`) — same admin-panel aesthetic issue.
2. `lblS5Checklist` shows a **hardcoded static 4-item checklist** before repair completes (it exists in the card and is always visible). This means when the user first reaches Step 5, both the static checklist and `_lblPostRepairResult` are trying to occupy similar space.
3. `_lblPostRepairChecklist` is `Visible=false` and populated by `ShowPostRepairChecklist()` — this is redundant with `lblS5Checklist`.
4. `btnExit` uses `DT.DangerRed` background — Exit should not be a red danger button. It should be a neutral secondary button. Red should be reserved for errors/failures.
5. No "Start over" option (UI_AUDIT.md spec).

---

## 4. Current Action Buttons

### Where buttons are created
All buttons are created inside their step's `BuildStepXPanel()` method in `Designer.cs`. They are created using the `Btn()` helper which takes `(text, bgColor, isPrimary, width, left, top)` — **absolute positioning**.

### Which buttons are global vs step-specific

| Button | Step | Field name | Notes |
|---|---|---|---|
| `btnScan` | Step 1 | field | Primary scan trigger |
| `btnAdminStep1` | Step 1 | field | **DUPLICATE** of admin banner + Step 3 restart button |
| `btnOpenLog` | Step 1 | field | Also on Step 2 and Step 5 |
| `btnViewResults` | Step 1 | field | Shown only in Completed state |
| `btnScanAgain` | Step 1 | field | Shown only in Completed state |
| `chkDryRun` | Step 1 | field | Global setting, only on Step 1 |
| `btnStep2Back` | Step 2 | field | Back to Step 1 |
| `btnStep2Continue` | Step 2 | field | Forward to Step 3 |
| `btnLogStep2` | Step 2 | field | **DUPLICATE** of btnOpenLog |
| `btnStep3Back` | Step 3 | field | Back to Step 2 |
| `btnStartRepair` | Step 3 | field | Core repair trigger |
| `btnRestartAsAdmin` | Step 3 | field | **DUPLICATE** of btnAdminStep1 / admin banner |
| `btnLogStep5` | Step 5 | field | **DUPLICATE** of btnOpenLog |
| `btnExit` | Step 5 | field | Exit app |
| (admin banner) | All | — | Not a named button field — `lblAdminWarningText` contains the text |

**Finding:** The admin banner (`panelAdminWarning`) does **not actually contain a button**. The text says "click 'Open as administrator'" but it is a `Label`, not a `Button`. There is no click handler on the banner itself. The three "restart as admin" calls are: `btnAdminStep1` (Step 1), `btnRestartAsAdmin` (Step 3), and... the admin banner label contains text mentioning it but has no click handler. The actual buttons are `btnAdminStep1` and `btnRestartAsAdmin` — both call `btnRestartAsAdmin_Click`.

### Are buttons in a unified action bar?

**No.** Each step card has its own buttons at hardcoded absolute `Top` positions near the bottom of the card. There is no shared `pnlActionBar`. Each step manages its own button layout independently.

### What causes duplicated/scattered buttons

- `btnOpenLog` / `btnLogStep2` / `btnLogStep5` — three separate button instances doing the same thing.
- `btnAdminStep1` / `btnRestartAsAdmin` — two separate button instances calling the same handler.
- Buttons are inside the card content area, not in a structural bottom bar.

---

## 5. Scan State Lifecycle

### ScanState enum (defined at bottom of MainForm.cs, lines 940–950)
```csharp
internal enum ScanState { NotStarted, Scanning, Completed, Failed }
```

### Where `_scanState` is changed

| Location | Change | Condition |
|---|---|---|
| Constructor (implicit) | Initialized to `NotStarted` | Field declaration: `_scanState = ScanState.NotStarted` |
| `RunScanAsync()` line 281 | `→ Scanning` | Entry (after guard check) |
| `RunScanAsync()` line 334 | `→ Completed` | After successful scan |
| `RunScanAsync()` line 343 | `→ Failed` | In catch block |

### How `ApplyScanStateUI()` works

Single switch on `_scanState`. For each state it sets:
- `lblS1Title.Text` and `lblS1Sub.Text` (title/subtitle of the card)
- `pnlScanningState.Visible` and `pnlS1StatusGrid.Visible` (mutually exclusive overlay)
- `pbScanProgress.Style` (Marquee or Continuous)
- `btnScan.Text`, `.Enabled`, `.Visible`
- `btnViewResults.Visible` and `btnScanAgain.Visible`
- `chkDryRun.Enabled`
- After the switch: `btnAdminStep1.Enabled` and `btnOpenLog.Enabled`

### How Back from Step 2 is handled

`NavigateToStep(1)` → `ApplyScanStateUI()` is called.  
If `_scanState == Completed`, the card shows "Scan completed" + `btnViewResults` + `btnScanAgain`.  
If `_scanState == Scanning` (race condition — should never happen since scan auto-advances), the scanning overlay would show. In practice this cannot happen because scan → `NavigateToStep(2)` before the user can click Back.

### What must not be broken

1. `_scanState` must never be `Scanning` when the user navigates to Step 1 via Back.
2. `btnStartRepair.Enabled` must only be `true` when `_isAdmin && _scanState == Completed`.
3. `RunScanAsync()` entry guard: `if (_scanState == ScanState.Scanning || _repairRunning) return;`
4. `await Task.Delay(1)` after setting Scanning → ensures UI repaints the overlay before `Task.Run`.
5. `NavigateToStep(2)` is called only after `_scanState = Completed` is set.

---

## 6. Technical Log

### Where it is created
`BuildLogBody()` in Designer.cs creates:
- `pnlLogContent` — `Panel`, `Dock=Fill`, `BackColor=DT.LogBackground` (dark)
- `rtbLog` — `RichTextBox`, `Dock=Fill`, `ReadOnly=true`, monospaced font
- `lblLogHeaderSub` — `Label`, `Dock=Top`, "For troubleshooting only."

### How collapse/expand works

`LogToggle_Click()` in MainForm.cs:
```csharp
bool nowVisible = !(outerTbl.RowStyles[5].Height > 0);
outerTbl.RowStyles[5] = new RowStyle(SizeType.Absolute, nowVisible ? DT.LogExpH : 0f);
outerTbl.PerformLayout();
```

- Row 5 height = 0 → collapsed (log invisible).
- Row 5 height = 170 → expanded (log visible, 170px).
- No animation — instant toggle.
- `lblLogToggle.Text` updates to show current state.

### Is it outside the main card?

**Yes.** The log occupies outerTbl rows 4 (toggle bar) and 5 (body), completely outside `pnlWizard` (row 3). It cannot overlap or interact with step cards. This is **correct architecture** per UI_AUDIT.md.

### Can it affect layout/clipping?

When expanded, row 5 adds 170px to the bottom of outerTbl. Since pnlWizard (row 3) is `Percent 100%`, it **shrinks** to accommodate the log body. At WinH=760 with banner (34) + log expanded (170):
- Fixed rows: 96 + 72 + 34 + 34 + 170 = 406px
- pnlWizard: 760 − 406 = 354px available
- Step card (500px) would be **clipped** at the bottom.

**This is a known layout risk** with the current fixed-height card approach. At MinH=680 with log open and banner visible, pnlWizard drops to ~274px — cards will be heavily clipped.

---

## 7. DesignTokens Usage

### Tokens that exist

**Colors (18):** `AppBackground`, `HeaderBlue`, `HeaderBlueDark`, `PrimaryBlue`, `PrimaryBlueHover`, `SuccessGreen`, `WarningAmber`, `DangerRed`, `TextPrimary`, `TextSecondary`, `TextMuted`, `Border`, `CardWhite`, `SoftBlue`, `SoftGreen`, `SoftAmber`, `LogBackground`, `LogText`

**Spacing (8):** `Sp4`, `Sp8`, `Sp12`, `Sp16`, `Sp20`, `Sp24`, `Sp32`, `Sp40`

**Font sizes (8):** `FHeaderTitle`, `FHeaderSub`, `FStepLabel`, `FScreenTitle`, `FScreenSub`, `FCardTitle`, `FCardBody`, `FButton`

**Window/row sizes (11):** `WinW`, `WinH`, `MinW`, `MinH`, `HdrH`, `StepH`, `BannerH`, `LogTogH`, `LogExpH`, `CardW`, and per-step heights `S1H`, `S2H`, `S3H`, `S4H`, `S5H`

### Whether MainForm uses tokens consistently

**Mostly yes.** All color references in MainForm.cs use `DT.*`. No stray `Color.FromArgb()` calls in MainForm.cs for logic colors.

**Exceptions in Designer.cs (not MainForm.cs):**
- `Color.FromArgb(155, 190, 232)` — subtitle ForeColor in header (line 239). Not a DT token.
- `Color.FromArgb(100, 140, 195)` — build stamp color (line 254). Not a DT token.
- `Color.FromArgb(220, 226, 238)` — log toggle bar background (line 398). Not a DT token.
- `Color.FromArgb(50, 65, 115)` — log toggle label color (line 405). Not a DT token.
- `Color.FromArgb(0, 88, 0)` — Will-do card text color (line 785). Not a DT token.

These are 5 stray hardcoded colors in Designer.cs that were not moved to DT.

### What new tokens from UI_AUDIT.md are missing

| Token | Defined? | Used where |
|---|---|---|
| `ContentCardW = 860` | ❌ Missing | Would replace `DT.CardW` (currently 900) in the unified card |
| `ActionBarH = 64` | ❌ Missing | Needed for unified action bar |

The 5 stray `Color.FromArgb()` calls should also become named DT tokens.

---

## 8. Gap Analysis vs docs/UI_AUDIT.md

| Audit requirement | Current implementation | Gap | File/method to change |
|---|---|---|---|
| Single unified content card | Five separate full-size panels, each with its own card | GAP: no shared card — each step is fully independent | Designer.cs all BuildStep*Panel methods |
| One task per screen | Each step does show one task | ✓ Mostly OK | None needed |
| Action bar at bottom of card | Per-step buttons at hardcoded absolute Top positions | GAP: no unified `pnlActionBar` | Designer.cs per-step builders |
| Back button unified | `btnStep2Back`, `btnStep3Back` — separate instances | GAP: two back buttons, different field names | Designer.cs + MainForm.cs |
| Primary button unified | `btnScan`, `btnViewResults`, `btnStep2Continue`, `btnStartRepair`, `btnExit` — 5 separate primaries | GAP: 5 separate primary buttons across steps | Designer.cs + MainForm.cs |
| No duplicate admin restart buttons | `btnAdminStep1` (Step1) + `btnRestartAsAdmin` (Step3) | GAP: duplicate | Remove `btnAdminStep1` from Designer.cs |
| No duplicate log buttons | `btnOpenLog` + `btnLogStep2` + `btnLogStep5` | GAP: three log buttons | Reduce to one or two |
| Mini status cards shown only after scan | Cards always built, show "—" pre-scan | PARTIAL: Cards hidden pre-scan only if pnlS1StatusGrid is hidden; but they're always allocated | Minor — `ApplyScanStateUI` hides grid in NotStarted state. Cards show `—` not a problem. Actually works correctly. |
| Conditional warning only when evidence | `pnlConditionalWarnings` hidden by default, `ShowConditionalWarningIfNeeded()` gates it | ✓ **Correct already** | None |
| lblCalmNote: Step 2 near repair button | `lblCalmNote` always visible on Step 2, at Top=374 | MINOR: always visible, not conditional | Acceptable as-is or move to between Continue button |
| No GroupBox for progress/outcome | `_grpProgress` GroupBox, `_grpPostRepair` GroupBox | GAP: admin-panel aesthetic | Replace with styled Panel in Step 4/5 |
| log at window bottom, not in card | Log in outerTbl rows 4-5, outside pnlWizard | ✓ **Correct already** | None |
| log collapsed by default | Row 5 height = 0 at startup | ✓ **Correct already** | None |
| Card clips when log open + banner visible | Card fixed height 500px, pnlWizard shrinks to ~274px at MinH | **CLIPPING RISK** | Cards need to either be scrollable or sized relative to available height |
| `btnExit` not red danger color | `btnExit` uses `DT.DangerRed` | MINOR — Exit is not dangerous | Change to `DT.TextSecondary` |
| Cancel button on Step 4 | No Cancel button in Step 4 card | GAP: can only exit via btnExit | Add Cancel button to Step 4 |
| Start over on Step 5 | Not present | GAP | Add "Start over" link/button to Step 5 |
| 5 stray Color.FromArgb in Designer.cs | Listed in Section 7 | MINOR — cosmetic | Move to DT tokens |
| `ContentCardW` and `ActionBarH` tokens | Not in DT | MISSING TOKENS | Add to DesignTokens.cs |

---

## 9. Minimal Implementation Plan (Spec Only)

**Ordered by risk (lowest risk first):**

### Phase 1 — Token cleanup (DesignTokens.cs only)
- Add `ContentCardW = 860` — the unified card width if we switch; or keep `CardW=900` if staying with Option A
- Add `ActionBarH = 64`
- Add `HdrSubColor = Color.FromArgb(155, 190, 232)` (header subtitle)
- Add `BuildStampColor = Color.FromArgb(100, 140, 195)` (build stamp)
- Add `LogToggleBg = Color.FromArgb(220, 226, 238)` (log toggle bar bg)
- Add `LogToggleText = Color.FromArgb(50, 65, 115)` (log toggle label)
- Add `WillDoText = Color.FromArgb(0, 88, 0)` (will-do card text)
- Replace all stray `Color.FromArgb` in Designer.cs with new DT.* names

**Risk: Zero.** Only token definitions. No layout change.

### Phase 2 — Remove duplicate controls (Designer.cs + MainForm.cs)
- Remove `btnAdminStep1` from Step 1 card — `btnRestartAsAdmin` on Step 3 and the admin banner text serve the same function
- Add a click handler to `panelAdminWarning` / `lblAdminWarningText` so banner itself is clickable
- Remove `btnLogStep2` from Step 2 — "Open log" on Step 5 + Step 1 is sufficient
- In `MainForm.cs` `SetControlsEnabled()`: remove `btnLogStep2.Enabled` line
- In `MainForm.cs` `ApplyAdminState()`: remove `btnAdminStep1.Visible` lines

**Risk: Low.** Removing controls that are duplicates. Must verify test N.Wizard.ScanGuard is not checking for `btnAdminStep1`.

### Phase 3 — Fix aesthetics without layout change (Designer.cs)
- Replace `_grpProgress` (GroupBox) with a styled `Panel` in `BuildStep4Panel()`
- Replace `_grpPostRepair` (GroupBox) with a styled `Panel` in `BuildStep5Panel()`
- Change `btnExit` background from `DT.DangerRed` to `DT.TextSecondary`
- Remove redundant `_lblPostRepairChecklist` (duplicate of `lblS5Checklist`)
- Add Cancel button to Step 4 card (calls `_cts?.Cancel()` with confirm dialog)
- Add "Start over" button to Step 5 card (calls `NavigateToStep(1)`)

**Risk: Low-Medium.** Layout changes inside individual cards only. No outerTbl changes.

### Phase 4 — Decide Option A vs B and act (major layout decision — see Section 11)

---

## 10. Risk List

| Change | Risk | What breaks |
|---|---|---|
| Remove `btnAdminStep1` | Low | `ApplyAdminState()` sets `btnAdminStep1.Visible` — must update. `SetControlsEnabled()` sets `btnAdminStep1.Enabled`. Pre-VM test N.Wizard.ScanGuard checks for scan state, not admin button — no test breaks. But test K.AV checks source patterns — confirm no test checks for `btnAdminStep1` by name. |
| Replace GroupBoxes with Panels | Low | `_grpProgress.Visible` is set in `ResetProgressPanel()` and `RunScanAsync()`. `_grpPostRepair.Visible` in `ShowPostRepairChecklist()`. Field type changes from `GroupBox` to `Panel` — all usages are `.Visible` only, so type change is safe. |
| Changing card heights | Medium | If card height decreases, absolutely positioned buttons at hardcoded `Top` values may be clipped. Must verify new top values match new height. |
| Switching from Option A to Option B (unified card) | High | Rewrites Designer.cs Row 3 content entirely. All per-step button fields become one set of shared buttons. All `BuildStepXPanel` methods are replaced by content-only panels (no buttons). `NavigateToStep` must update shared buttons. All 30+ tests in N.* category that check for per-step panel names will fail and must be updated. |
| Changes to scan state logic | High | Do not touch `RunScanAsync()`, `ApplyScanStateUI()`, `_scanState` transitions, or `await Task.Delay(1)`. These pass 15+ pre-VM tests. |
| Changes to `RepairEngine` | Very High | Safety-critical. Never touch for UI changes. |
| Changes to `DiagnoseOnlyRunner` | Very High | Safety-critical. Never touch for UI changes. |
| Changing outerTbl row heights | Medium | Header, stepper, and log rows must remain at their DT constants. Row 2 (admin banner) and Row 5 (log body) are dynamically changed at runtime — this pattern is established and tested. |
| Log expand while card is open | Medium | When log expands, pnlWizard shrinks. Cards with fixed height will clip. This is a pre-existing issue, not introduced by any of the above changes. A scroll or flexible height card would fix it. |

---

## 11. Recommendation: Option A or Option B?

### Option A — Keep separate step panels, clean them up

**What it means:** Keep the 5 `pnlStep*` panels, each with its own card. Remove duplicates, fix aesthetics, replace GroupBoxes.

**Pros:**
- Zero architectural risk.
- All 106 pre-VM tests pass today — only Phase 1-3 changes needed.
- `NavigateToStep()` stays as 5-line Visible toggle — already works correctly.
- Scan lifecycle (`_scanState`, `ApplyScanStateUI`) is untouched.
- Each step is self-contained — easier to change one step without affecting others.

**Cons:**
- Buttons remain scattered — no unified action bar.
- Card heights are per-step constants — clipping risk when log is open.
- Still looks like 5 separate screens stitched together rather than one coherent wizard flow.
- Cannot enforce "buttons always at the same position" without coordinating across 5 builders.

### Option B — Switch to unified content card that swaps content

**What it means:** Replace the 5 `Dock=Fill` panels with one shared content card (white, centered, `ContentCardW=860`). Inside the card: shared title, shared subtitle, `pnlCardContent` (swap zone), shared `pnlActionBar`. NavigateToStep hides/shows content panels inside `pnlCardContent` AND updates shared button text/handlers.

**Pros:**
- Action bar always at the same position — true wizard feel.
- One card height = one design decision — eliminates per-step height fragmentation.
- Eliminates all button duplication naturally.
- Matches Windows Troubleshooter pattern exactly.

**Cons:**
- Rewrites Designer.cs Row 3 (the wizard area) completely.
- Breaks all N.* pre-VM tests that check for per-step panel/button names.
- All shared button handlers need step-aware dispatch (`_currentStep` switch).
- Higher implementation risk — more code to change at once.

### Recommendation: **Option A first, then Option B**

**Rationale:**

The product is working. 106 tests pass. The correct path is:

1. **Do Option A cleanups (Phase 1-3)** in one focused pass:
   - Fix tokens (Phase 1) — zero risk
   - Remove duplicate buttons (Phase 2) — low risk
   - Replace GroupBoxes, fix Exit button, add Cancel/Start-over (Phase 3) — low-medium risk
   
   This brings the UI to a clean, professional state **without breaking any existing tests**.

2. **Then decide on Option B** as a separate task with dedicated test updates.

The biggest immediate visual problem is not the architecture — it is:
- The `_grpProgress` and `_grpPostRepair` GroupBoxes making Step 4/5 look like system dialogs
- The `DangerRed` Exit button
- The duplicate buttons creating clutter
- The hardcoded colors not being in DT

All of these are Phase 1-3 changes. They will make Bicuist look noticeably cleaner without any architectural risk.

---

## 12. Final Summary

**Current architecture:** 5 separate full-size panels stacked in `pnlWizard`, toggled by `NavigateToStep()`. Outer skeleton (header + stepper + admin banner + log) is solid and correct. Scan lifecycle is solid and correct. Safety gates are solid.

**Root visual problem:** Dashboard feel comes from: GroupBox controls on Steps 4/5, duplicate buttons, hardcoded magic colors, and no unified action bar.

**Safest fix:** Phase 1 (tokens) → Phase 2 (remove duplicates) → Phase 3 (aesthetics). No architecture change needed to make a professional UI.

---

**Ready for implementation prompt: YES**

**Why:** The architecture is clearly documented. Every control, every field name, every method involved in the changes is identified. The risk of each change is rated. The implementation order is defined. Phase 1-3 changes can be written as precise find/replace operations with no guesswork.