using CleanupTool.UI;

namespace CleanupTool;

// ─────────────────────────────────────────────────────────────────────────────
// MainForm.Designer.cs — Bicuist screenshot-visual build (TLP-only)
//
// Layout philosophy:
//   • ZERO absolute coordinates inside step content.
//   • Every step uses: AddWideMargins(stepPanel) → vertical single-column TLP.
//   • Button rows use 3-column horizontal TLP (primary | spacer | secondary).
//   • Status grid, result cards, will-do cards — all TLP-based.
//   • This eliminates Anchor/Width/position bugs from invisible-panel initial state.
//
// Visual: taller header (120px), white surface, colored result cards, info bar.
// ─────────────────────────────────────────────────────────────────────────────

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    // ── Outer structure ───────────────────────────────────────────────────────
    private TableLayoutPanel outerTbl;
    private Panel panelHeader;
    private Label lblTitle, lblSubtitle, lblBuildStamp;
    private Panel pnlStepBar;
    private Panel pnlStepCell1, pnlStepCell2, pnlStepCell3, pnlStepCell4, pnlStepCell5;
    private Label lblStep1, lblStep2, lblStep3, lblStep4, lblStep5;
    private Label lblStepNum1, lblStepNum2, lblStepNum3, lblStepNum4, lblStepNum5;
    private Panel panelAdminWarning;
    private Label lblAdminWarningText;
    private Panel pnlWizard;
    private Panel pnlLogToggle;
    private Label lblLogToggle;
    private Panel pnlLogContent;
    private Label lblLogHeaderSub;
    private RichTextBox rtbLog;

    // ── Step 1 — Scan ─────────────────────────────────────────────────────────
    private Panel  pnlStep1;
    private Label  lblS1Title, lblS1Sub, lblAdminStatus;
    private Label  lblS1AdminVal, lblS1BootVal, lblS1DiskVal, lblS1WUVal;
    private Panel  pnlS1StatusGrid, pnlScanningState;
    private Label  lblScanStatus, lblScanSubtext;
    private ProgressBar pbScanProgress;
    private Button btnScan, btnOpenLog, btnViewResults, btnScanAgain;
    private CheckBox chkDryRun;

    // ── Step 2 — Results ──────────────────────────────────────────────────────
    private Panel  pnlStep2;
    private Label  lblS2Title, lblS2Sub;
    private TableLayoutPanel pnlS2Cards;
    private Panel  pnlCard1, pnlCard2, pnlCard3, pnlCard4;
    private Label  lblCard1Title, lblCard1Body, lblCard1Sub;
    private Label  lblCard2Title, lblCard2Body;
    private Label  lblCard3Title, lblCard3Conf, lblCard3Sub;
    private Label  lblCard4Title, lblCard4Body;
    private Panel  pnlConditionalWarnings;
    private Label  lblConditionalWarningText, lblCalmNote;
    // Hidden compat
    private Panel  panelDetectedIssue, panelSummary;
    private Label  lblDetectedIssueHeader, lblDetectedIssue, lblRepairRecommended;
    private Label  lblWinVersionKey, lblWinVersionVal, lblOsBuildKey, lblOsBuildVal;
    private Label  lblArchKey, lblArchVal, lblAdminKey, lblAdminVal;
    private Label  lblLastBootKey, lblLastBootVal, lblDiskSpaceKey, lblDiskSpaceVal;
    private Label  lblWuauservKey, lblWuauservVal, lblBitsKey, lblBitsVal;
    private Label  lblPendingRebootKey, lblPendingRebootVal;
    private Label  lblFailedUpdateKey,  lblFailedUpdateVal;
    private Button btnStep2Back, btnStep2Continue;

    // ── Step 3 — Prepare ──────────────────────────────────────────────────────
    private Panel  pnlStep3;
    private Label  lblS3Title, lblS3Sub;
    private Panel  pnlWillDoCard, pnlWillNotDoCard;
    private Label  lblWillDoList, lblWillNotDoList;
    private Button btnStep3Back, btnStartRepair, btnRestartAsAdmin;

    // ── Step 4 — Repair ───────────────────────────────────────────────────────
    private Panel  pnlStep4;
    private Label  lblS4Title, lblS4Sub;
    private Panel  _pnlProgress;
    private Label  _lblCurrentStep, _lblStepCounter;
    private ProgressBar _progressBar;
    private Panel  panelChecklistOuter;
    private Label  lblChecklistHeader;
    private Panel  panelChecklist;
    private Button btnCancelRepair;

    // ── Step 5 — Restart ──────────────────────────────────────────────────────
    private Panel  pnlStep5;
    private Label  lblS5Title, lblS5Sub, lblS5Checklist;
    private Panel  _pnlPostRepair;
    private Label  _lblPostRepairResult;
    private Button btnLogStep5, btnExit;

    // ── Hidden diagnosis compat ───────────────────────────────────────────────
    private GroupBox _grpDiagnosis;
    private Label _lblDiagCause, _lblDiagConfidence, _lblDiagWarning;
    private Label _lblDiagEvidence, _lblDiagSteps, _lblDiagToolCanFix, _lblDiagNeedsManual;

    // ─────────────────────────────────────────────────────────────────────────

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        SuspendLayout();

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize    = new Size(DT.WinW, DT.WinH);
        MinimumSize   = new Size(DT.MinW, DT.MinH);
        Text          = AppInfo.AppName;
        Font          = new Font("Segoe UI", 9.5f);
        BackColor     = DT.SurfaceWhite;
        StartPosition = FormStartPosition.CenterScreen;
        Icon          = CreateBicuistIcon();

        // 6-row outer TLP
        outerTbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        outerTbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        outerTbl.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.HdrH));
        outerTbl.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.StepH));
        outerTbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 0f));
        outerTbl.RowStyles.Add(new RowStyle(SizeType.Percent,  100f));
        outerTbl.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.LogTogH));
        outerTbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 0f));
        Controls.Add(outerTbl);

        outerTbl.Controls.Add(BuildHeaderRow(),   0, 0);
        outerTbl.Controls.Add(BuildStepperRow(),  0, 1);
        outerTbl.Controls.Add(BuildAdminBanner(), 0, 2);

        pnlWizard = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        outerTbl.Controls.Add(pnlWizard, 0, 3);

        outerTbl.Controls.Add(BuildLogToggle(), 0, 4);
        outerTbl.Controls.Add(BuildLogBody(),   0, 5);

        // Reverse-add so pnlStep1 ends up at the front (Controls[0])
        pnlWizard.Controls.Add(BuildHiddenCompat());
        pnlWizard.Controls.Add(BuildStep5Panel());
        pnlWizard.Controls.Add(BuildStep4Panel());
        pnlWizard.Controls.Add(BuildStep3Panel());
        pnlWizard.Controls.Add(BuildStep2Panel());
        pnlWizard.Controls.Add(BuildStep1Panel());

        ResumeLayout(false);
        PerformLayout();
    }

    // ─────────────────────────────────────────────────────────────────────────

    private Panel BuildHeaderRow()
    {
        panelHeader = new Panel { Dock = DockStyle.Fill, BackColor = DT.HeaderBlue };
        var ctr = MakeCentering(DT.WinW, Color.Transparent);
        var hdr = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = Color.Transparent,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        hdr.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        hdr.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260f));
        hdr.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var left = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        var logo = new Panel { Left = DT.Sp40, Top = 34, Width = 52, Height = 52, BackColor = DT.PrimaryBlue };
        logo.Controls.Add(new Label
        {
            Text = "B", Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            ForeColor = Color.White, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter
        });
        lblTitle = new Label
        {
            Text = AppInfo.AppName, ForeColor = Color.White, AutoSize = false,
            Font = new Font("Segoe UI", DT.FHeaderTitle, FontStyle.Bold),
            Left = DT.Sp40 + 66, Top = 22, Width = 800, Height = 52,
            TextAlign = ContentAlignment.MiddleLeft
        };
        lblSubtitle = new Label
        {
            Text = AppInfo.AppSubtitle, ForeColor = DT.HdrSubColor, AutoSize = false,
            Font = new Font("Segoe UI", DT.FHeaderSub),
            Left = DT.Sp40 + 66, Top = 78, Width = 800, Height = 26,
            TextAlign = ContentAlignment.MiddleLeft
        };
        left.Controls.Add(logo);
        left.Controls.Add(lblTitle);
        left.Controls.Add(lblSubtitle);

        var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        lblBuildStamp = new Label
        {
            Text = $"Build: {AppInfo.BuildStamp}",
            Font = new Font("Segoe UI", 8f), ForeColor = DT.BuildStampColor,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, DT.Sp12, 0)
        };
        right.Controls.Add(lblBuildStamp);

        hdr.Controls.Add(left,  0, 0);
        hdr.Controls.Add(right, 1, 0);
        ctr.Controls.Add(hdr, 1, 0);
        panelHeader.Controls.Add(ctr);
        return panelHeader;
    }

    private Panel BuildStepperRow()
    {
        pnlStepBar = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        pnlStepBar.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = DT.SurfaceBorder });

        var ctr = MakeCentering(DT.WinW - 2 * DT.ContentMargin, Color.Transparent);
        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 9, RowCount = 1,
            BackColor = Color.Transparent,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        foreach (float p in new[] { 17.5f, 4.375f, 17.5f, 4.375f, 17.5f, 4.375f, 17.5f, 4.375f, 10.875f })
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, p));

        string[] names = { "Scan", "Results", "Prepare", "Repair", "Restart" };
        var badges = new Panel[5]; var nums = new Label[5]; var lbels = new Label[5];

        for (int i = 0; i < 5; i++)
        {
            var inner = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Color.Transparent,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
                Padding = Padding.Empty, Margin = Padding.Empty
            };
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));

            var badgeCtr = MakeCentering(36, Color.Transparent);
            var badge = new Panel { Dock = DockStyle.Fill, BackColor = DT.Border };
            var num = new Label
            {
                Text = (i + 1).ToString(), Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = DT.TextSecondary, BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };
            badge.Controls.Add(num);
            badgeCtr.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 0);
            badgeCtr.Controls.Add(badge, 1, 0);
            badgeCtr.Controls.Add(new Panel { Dock = DockStyle.Fill }, 2, 0);

            var namelbl = new Label
            {
                Text = names[i], Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", DT.FStepLabel),
                ForeColor = DT.TextSecondary, BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };

            inner.Controls.Add(badgeCtr, 0, 0);
            inner.Controls.Add(namelbl,  0, 1);

            var cell = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            cell.Controls.Add(inner);

            badges[i] = badge; nums[i] = num; lbels[i] = namelbl;
            tbl.Controls.Add(cell, i * 2, 0);

            if (i < 4)
            {
                var conn = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                    BackColor = Color.Transparent,
                    CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
                    Padding = Padding.Empty, Margin = Padding.Empty
                };
                conn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                conn.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
                conn.RowStyles.Add(new RowStyle(SizeType.Absolute, 2f));
                conn.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
                conn.Controls.Add(new Panel { BackColor = Color.Transparent }, 0, 0);
                conn.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.Border }, 0, 1);
                conn.Controls.Add(new Panel { BackColor = Color.Transparent }, 0, 2);
                tbl.Controls.Add(conn, i * 2 + 1, 0);
            }
        }

        pnlStepCell1 = badges[0]; pnlStepCell2 = badges[1]; pnlStepCell3 = badges[2];
        pnlStepCell4 = badges[3]; pnlStepCell5 = badges[4];
        lblStepNum1  = nums[0];   lblStepNum2  = nums[1];   lblStepNum3  = nums[2];
        lblStepNum4  = nums[3];   lblStepNum5  = nums[4];
        lblStep1     = lbels[0];  lblStep2     = lbels[1];  lblStep3     = lbels[2];
        lblStep4     = lbels[3];  lblStep5     = lbels[4];

        ctr.Controls.Add(tbl, 1, 0);
        pnlStepBar.Controls.Add(ctr);
        return pnlStepBar;
    }

    private Panel BuildAdminBanner()
    {
        panelAdminWarning = new Panel { Dock = DockStyle.Fill, BackColor = DT.SoftAmber, Cursor = Cursors.Hand };
        lblAdminWarningText = new Label
        {
            Text = "  Administrator permission required — click here to reopen as administrator.",
            Font = new Font("Segoe UI", 9f), ForeColor = DT.WarningAmber,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(DT.Sp12, 0, 0, 0), Cursor = Cursors.Hand
        };
        panelAdminWarning.Controls.Add(lblAdminWarningText);
        panelAdminWarning.Click   += btnRestartAsAdmin_Click;
        lblAdminWarningText.Click += btnRestartAsAdmin_Click;
        return panelAdminWarning;
    }

    private Panel BuildLogToggle()
    {
        pnlLogToggle = new Panel { Dock = DockStyle.Fill, BackColor = DT.LogToggleBg, Cursor = Cursors.Hand };
        lblLogToggle = new Label
        {
            Text = "  Technical log   [click to expand]",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = DT.LogToggleText,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
        };
        pnlLogToggle.Controls.Add(lblLogToggle);
        pnlLogToggle.Click += LogToggle_Click;
        lblLogToggle.Click += LogToggle_Click;
        return pnlLogToggle;
    }

    private Panel BuildLogBody()
    {
        pnlLogContent = new Panel { Dock = DockStyle.Fill, BackColor = DT.LogBackground };
        lblLogHeaderSub = new Label
        {
            Text = "For troubleshooting only.", Font = new Font("Segoe UI", 8f),
            ForeColor = DT.TextSecondary, Dock = DockStyle.Top, Height = 18,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(DT.Sp8, 0, 0, 0)
        };
        rtbLog = new RichTextBox
        {
            ReadOnly = true, BackColor = DT.LogBackground, ForeColor = DT.LogText,
            Font = IsFontAvailable("Cascadia Code")
                ? new Font("Cascadia Code", 8.5f)
                : new Font("Consolas", 8.5f),
            ScrollBars = RichTextBoxScrollBars.Vertical,
            WordWrap = true, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None
        };
        pnlLogContent.Controls.Add(rtbLog);
        pnlLogContent.Controls.Add(lblLogHeaderSub);
        return pnlLogContent;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Step panels — each uses AddWideMargins → vertical TLP (no absolute coords)
    // ─────────────────────────────────────────────────────────────────────────

    private Panel BuildStep1Panel()
    {
        pnlStep1 = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite, Visible = false };
        var content = AddWideMargins(pnlStep1);

        // ── Vertical step TLP ──────────────────────────────────────────────────
        var t = MakeStepTlp(13);
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));  // 0  top gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));  // 1  title
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));  // 2  subtitle
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  8f));  // 3  gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  1f));  // 4  divider
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  8f));  // 5  gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,110f));  // 6  status / scanning
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  8f));  // 7  gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  1f));  // 8  divider
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 10f));  // 9  gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.ActionButtonH)); // 10  buttons
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  8f));  // 11 gap
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // 12 filler

        // Row 0 — top gap (empty)
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);

        // Row 1 — title
        lblS1Title = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Start with a safe scan",
            Font = new Font("Segoe UI", DT.FScreenTitleLg, FontStyle.Bold),
            ForeColor = DT.TextPrimary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS1Title, 0, 1);

        // Row 2 — subtitle
        lblS1Sub = new Label
        {
            Dock = DockStyle.Fill,
            Text = "This checks Windows Update state without changing your PC.",
            Font = new Font("Segoe UI", DT.FScreenSub),
            ForeColor = DT.TextSecondary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS1Sub, 0, 2);

        // Row 3 — gap; Row 4 — divider; Row 5 — gap
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 3);
        t.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceBorder }, 0, 4);
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 5);

        // Row 6 — status grid / scanning overlay (stacked panels)
        var statusHolder = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };

        // 4 mini status cards TLP
        pnlS1StatusGrid = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        var miniTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1,
            BackColor = Color.Transparent,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        for (int i = 0; i < 4; i++) miniTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        miniTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        lblS1AdminVal = MakeMiniCard(miniTlp, 0, "Administrator:");
        lblS1BootVal  = MakeMiniCard(miniTlp, 1, "Last boot:");
        lblS1DiskVal  = MakeMiniCard(miniTlp, 2, "Free disk (C:):");
        lblS1WUVal    = MakeMiniCard(miniTlp, 3, "Windows Update:");
        lblAdminStatus = lblS1AdminVal;
        pnlS1StatusGrid.Controls.Add(miniTlp);

        // Scanning overlay
        pnlScanningState = new Panel { Dock = DockStyle.Fill, BackColor = DT.SoftBlue, Visible = false };
        var scanTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            BackColor = DT.SoftBlue,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = new Padding(DT.Sp16), Margin = Padding.Empty
        };
        scanTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        scanTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        scanTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
        scanTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 14f));
        scanTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        lblScanStatus = new Label
        {
            Dock = DockStyle.Fill, Text = "Scanning Windows Update state...",
            Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = DT.PrimaryBlue,
            TextAlign = ContentAlignment.MiddleLeft
        };
        lblScanSubtext = new Label
        {
            Dock = DockStyle.Fill, Text = "This is read-only. No changes are being made.",
            Font = new Font("Segoe UI", 9.5f), ForeColor = DT.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        pbScanProgress = new ProgressBar
        {
            Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 25
        };
        scanTlp.Controls.Add(lblScanStatus,  0, 0);
        scanTlp.Controls.Add(lblScanSubtext, 0, 1);
        scanTlp.Controls.Add(pbScanProgress, 0, 2);
        scanTlp.Controls.Add(new Panel { BackColor = DT.SoftBlue }, 0, 3);
        pnlScanningState.Controls.Add(scanTlp);

        // Add pnlScanningState before pnlS1StatusGrid: scanning is Controls[0]=front
        statusHolder.Controls.Add(pnlScanningState);
        statusHolder.Controls.Add(pnlS1StatusGrid);
        t.Controls.Add(statusHolder, 0, 6);

        // Rows 7–9 — gaps & divider
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 7);
        t.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceBorder }, 0, 8);
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 9);

        // Row 10 — button row
        var btnRow = MakeButtonRowPanel(out btnScan, out btnOpenLog, out btnViewResults, out btnScanAgain);
        btnScan.Click        += btnScan_Click;
        btnOpenLog.Click     += btnOpenLog_Click;
        btnViewResults.Click += btnViewResults_Click;
        btnScanAgain.Click   += btnScanAgain_Click;
        t.Controls.Add(btnRow, 0, 10);

        // Row 11 — gap
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 11);

        // Row 12 — filler (contains checkbox at top)
        var filler = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        chkDryRun = new CheckBox
        {
            Text = "Dry run  (simulate — no system changes)",
            Font = new Font("Segoe UI", 9.5f), ForeColor = DT.TextSecondary,
            Dock = DockStyle.Top, Height = 26
        };
        filler.Controls.Add(chkDryRun);
        t.Controls.Add(filler, 0, 12);

        content.Controls.Add(t);
        return pnlStep1;
    }

    private Panel BuildStep2Panel()
    {
        pnlStep2 = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite, Visible = false };
        var content = AddWideMargins(pnlStep2);

        var t = MakeStepTlp(12);
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));               // 0  top gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));               // 1  title
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));               // 2  subtitle
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  9f));               // 3  gap+divider combo
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.ResultCardH));    // 4  result cards
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 12f));               // 5  gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));               // 6  info/warning bar
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  9f));               // 7  gap+divider combo
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.ActionButtonH));  // 8  buttons
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 12f));               // 9  gap
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));               // 10 filler
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 0f));                // 11 compat (hidden)

        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);

        lblS2Title = new Label
        {
            Dock = DockStyle.Fill, Text = "What we found",
            Font = new Font("Segoe UI", DT.FScreenTitleLg, FontStyle.Bold),
            ForeColor = DT.TextPrimary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS2Title, 0, 1);

        lblS2Sub = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Here's a summary of your scan. Review the information below and continue when you're ready.",
            Font = new Font("Segoe UI", DT.FScreenSub),
            ForeColor = DT.TextSecondary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS2Sub, 0, 2);

        // Row 3: combined gap+divider using a 2-row inner TLP
        var divRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        divRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        divRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 8f));
        divRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        divRow.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);
        divRow.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceBorder }, 0, 1);
        t.Controls.Add(divRow, 0, 3);

        // Row 4: 4 result cards
        pnlS2Cards = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        for (int i = 0; i < 4; i++) pnlS2Cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        pnlS2Cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        Label sub1; (pnlCard1, lblCard1Title, lblCard1Body, sub1) = BuildResultCard(
            "MAIN FINDING", "Run a scan to see findings.", "",
            DT.BlueCardBg, DT.BlueCardBorder, DT.BlueCardIconBg, DT.PrimaryBlue, "●");
        lblCard1Sub = sub1;

        Label dummySub2; (pnlCard2, lblCard2Title, lblCard2Body, dummySub2) = BuildResultCard(
            "WHAT IT MEANS", "", "",
            DT.GreenCardBg, DT.GreenCardBorder, DT.GreenCardIconBg, DT.SuccessGreen, "?");

        Panel dC3; Label dT3, dB3, dS3;
        (dC3, dT3, dB3, dS3) = BuildResultCard("CONFIDENCE", "—", "",
            DT.AmberCardBg, DT.AmberCardBorder, DT.AmberCardIconBg, DT.WarningAmber, "≡");
        pnlCard3 = dC3; lblCard3Title = dT3; lblCard3Conf = dB3; lblCard3Sub = dS3;

        Label dummySub4; (pnlCard4, lblCard4Title, lblCard4Body, dummySub4) = BuildResultCard(
            "RECOMMENDED NEXT STEP", "Click 'Start safe scan' first.", "",
            DT.BlueCardBg, DT.BlueCardBorder, DT.BlueCardIconBg, DT.PrimaryBlue, "→");

        pnlCard1.Margin = new Padding(0, 0, DT.CardGap / 2, 0);
        pnlCard2.Margin = new Padding(DT.CardGap / 2, 0, DT.CardGap / 2, 0);
        pnlCard3.Margin = new Padding(DT.CardGap / 2, 0, DT.CardGap / 2, 0);
        pnlCard4.Margin = new Padding(DT.CardGap / 2, 0, 0, 0);

        pnlS2Cards.Controls.Add(pnlCard1, 0, 0);
        pnlS2Cards.Controls.Add(pnlCard2, 1, 0);
        pnlS2Cards.Controls.Add(pnlCard3, 2, 0);
        pnlS2Cards.Controls.Add(pnlCard4, 3, 0);
        t.Controls.Add(pnlS2Cards, 0, 4);

        // Row 5: gap
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 5);

        // Row 6: info/warning bar — stacked; warning (Controls[0]=front) over info bar
        var infoHolder = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };

        // Conditional warning panel
        pnlConditionalWarnings = new Panel { Dock = DockStyle.Fill, BackColor = DT.SoftAmber, Visible = false };
        var cwInnerTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = DT.SoftAmber,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        cwInnerTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 4f));
        cwInnerTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        cwInnerTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        cwInnerTlp.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.WarningAmber }, 0, 0);
        lblConditionalWarningText = new Label
        {
            Dock = DockStyle.Fill, Text = "",
            Font = new Font("Segoe UI", DT.FCardBody), ForeColor = DT.WarningAmber,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(DT.Sp8, 0, DT.Sp8, 0)
        };
        cwInnerTlp.Controls.Add(lblConditionalWarningText, 1, 0);
        pnlConditionalWarnings.Controls.Add(cwInnerTlp);

        // Info bar (always visible when warning hidden)
        var infoBar = new Panel { Dock = DockStyle.Fill, BackColor = DT.InfoBarBorder };
        var infoInner = new Panel { Dock = DockStyle.Fill, BackColor = DT.InfoBarBg, Margin = new Padding(1) };
        var infoTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = DT.InfoBarBg,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        infoTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44f));
        infoTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        infoTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var iconCell = new Panel { Dock = DockStyle.Fill, BackColor = DT.InfoBarBg };
        var iconCirc = new Panel { Width = 22, Height = 22, Left = 11, Top = 15, BackColor = DT.InfoIconBg };
        iconCirc.Controls.Add(new Label
        {
            Text = "i", Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter
        });
        iconCell.Controls.Add(iconCirc);

        lblCalmNote = new Label
        {
            Dock = DockStyle.Fill,
            Text = "If Bicuist detects BitLocker, disk, or driver-related issues, specific guidance will appear before repair.",
            Font = new Font("Segoe UI", DT.FCardBody), ForeColor = DT.TextMuted,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(DT.Sp4, 0, DT.Sp8, 0)
        };
        infoTlp.Controls.Add(iconCell,   0, 0);
        infoTlp.Controls.Add(lblCalmNote, 1, 0);

        // Pad infoTlp with 1px margin using a wrapper
        var infoBarInner = new Panel { Dock = DockStyle.Fill, BackColor = DT.InfoBarBg };
        infoBarInner.Controls.Add(infoTlp);
        infoBar.Controls.Add(infoBarInner);

        // Warning in front (Controls[0]), info bar behind (Controls[1])
        infoHolder.Controls.Add(pnlConditionalWarnings);
        infoHolder.Controls.Add(infoBar);
        t.Controls.Add(infoHolder, 0, 6);

        // Row 7: gap+divider combo
        var divRow2 = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        divRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        divRow2.RowStyles.Add(new RowStyle(SizeType.Absolute, 8f));
        divRow2.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        divRow2.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);
        divRow2.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceBorder }, 0, 1);
        t.Controls.Add(divRow2, 0, 7);

        // Row 8: Back / Continue button row
        var s2BtnTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        s2BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96f));   // Back
        s2BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  100f));  // spacer
        s2BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148f));  // Continue
        s2BtnTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        btnStep2Back = Btn("Back", DT.TextSecondary, false);
        btnStep2Back.Dock = DockStyle.Fill;
        btnStep2Continue = Btn("Continue", DT.PrimaryBlue, true);
        btnStep2Continue.Dock = DockStyle.Fill;

        btnStep2Back.Click     += (_, _) => NavigateToStep(1);
        btnStep2Continue.Click += (_, _) => NavigateToStep(3);

        s2BtnTlp.Controls.Add(btnStep2Back,     0, 0);
        s2BtnTlp.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 1, 0);
        s2BtnTlp.Controls.Add(btnStep2Continue, 2, 0);
        t.Controls.Add(s2BtnTlp, 0, 8);

        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 9);
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 10);

        // Row 11: hidden compat controls
        panelDetectedIssue     = new Panel { Visible = false };
        lblDetectedIssueHeader = new Label { Visible = false };
        lblDetectedIssue       = new Label { Visible = false };
        lblRepairRecommended   = new Label { Visible = false };
        panelSummary           = new Panel { Visible = false };
        int sr = 0;
        (lblWinVersionKey, lblWinVersionVal)     = AddSumRow(panelSummary, "Windows version:", ref sr);
        (lblOsBuildKey,    lblOsBuildVal)         = AddSumRow(panelSummary, "OS build:",        ref sr);
        (lblArchKey,       lblArchVal)            = AddSumRow(panelSummary, "Architecture:",    ref sr);
        (lblAdminKey,      lblAdminVal)           = AddSumRow(panelSummary, "Admin:",           ref sr);
        (lblLastBootKey,   lblLastBootVal)         = AddSumRow(panelSummary, "Last boot:",       ref sr);
        (lblDiskSpaceKey,  lblDiskSpaceVal)        = AddSumRow(panelSummary, "Free disk:",       ref sr);
        (lblWuauservKey,   lblWuauservVal)         = AddSumRow(panelSummary, "WU service:",      ref sr);
        (lblBitsKey,       lblBitsVal)            = AddSumRow(panelSummary, "BITS:",            ref sr);
        (lblPendingRebootKey, lblPendingRebootVal) = AddSumRow(panelSummary, "Pending reboot:",  ref sr);
        (lblFailedUpdateKey,  lblFailedUpdateVal)  = AddSumRow(panelSummary, "Failed update:",   ref sr);
        var compatRow = new Panel { Dock = DockStyle.Fill, Visible = false };
        compatRow.Controls.Add(panelDetectedIssue);
        compatRow.Controls.Add(panelSummary);
        t.Controls.Add(compatRow, 0, 11);

        content.Controls.Add(t);
        return pnlStep2;
    }

    private Panel BuildStep3Panel()
    {
        pnlStep3 = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite, Visible = false };
        var content = AddWideMargins(pnlStep3);

        var t = MakeStepTlp(9);
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));               // 0  top gap
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));               // 1  title
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));               // 2  subtitle
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  9f));               // 3  gap+div
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,272f));               // 4  will-do cards
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  9f));               // 5  gap+div
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.ActionButtonH));  // 6  buttons
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 12f));               // 7  gap
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));               // 8  filler

        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);

        lblS3Title = new Label
        {
            Dock = DockStyle.Fill, Text = "Before repair",
            Font = new Font("Segoe UI", DT.FScreenTitleLg, FontStyle.Bold),
            ForeColor = DT.TextPrimary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS3Title, 0, 1);

        lblS3Sub = new Label
        {
            Dock = DockStyle.Fill, Text = "Review what Bicuist will do before continuing.",
            Font = new Font("Segoe UI", DT.FScreenSub),
            ForeColor = DT.TextSecondary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS3Sub, 0, 2);
        t.Controls.Add(MakeDividerCombo(), 0, 3);

        // Row 4: two will-do cards
        var s3tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        s3tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        s3tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        s3tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        pnlWillDoCard    = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, DT.CardGap / 2, 0) };
        pnlWillNotDoCard = new Panel { Dock = DockStyle.Fill, Margin = new Padding(DT.CardGap / 2, 0, 0, 0) };

        var wb = new Panel { Dock = DockStyle.Fill, BackColor = DT.GreenCardBorder, Padding = new Padding(1) };
        var wi = new Panel { Dock = DockStyle.Fill, BackColor = DT.SoftGreen };
        BuildWillDoCard(wi, "What Bicuist will do",
            "Create a restore point if available\r\n" +
            "Temporarily stop Windows Update services\r\n" +
            "Clear stuck Windows Update temporary state\r\n" +
            "Reset BITS job queue\r\n" +
            "Run DISM RestoreHealth (built-in Windows)\r\n" +
            "Run SFC /scannow (built-in Windows)\r\n" +
            "Restart Windows Update services",
            DT.SuccessGreen, DT.WillDoText, out lblWillDoList);
        wb.Controls.Add(wi);

        var nb = new Panel { Dock = DockStyle.Fill, BackColor = DT.CardBorderStrong, Padding = new Padding(1) };
        var ni = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        BuildWillDoCard(ni, "What Bicuist will NOT do",
            "Will not fix failing hard drives or hardware\r\n" +
            "Will not fix BIOS, TPM, Secure Boot, or BitLocker\r\n" +
            "Will not guarantee every update issue is solved\r\n" +
            "Will not delete personal files\r\n" +
            "Will not disable antivirus or Windows Defender\r\n" +
            "Will not install additional software",
            DT.TextSecondary, DT.TextPrimary, out lblWillNotDoList);
        nb.Controls.Add(ni);

        pnlWillDoCard.Controls.Add(wb);
        pnlWillNotDoCard.Controls.Add(nb);
        s3tbl.Controls.Add(pnlWillDoCard,    0, 0);
        s3tbl.Controls.Add(pnlWillNotDoCard, 1, 0);
        t.Controls.Add(s3tbl, 0, 4);

        t.Controls.Add(MakeDividerCombo(), 0, 5);

        // Row 6: buttons  Back | spacer | Continue-to-repair + Restart-as-admin
        var s3BtnTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        s3BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96f));
        s3BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        s3BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200f));
        s3BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180f));
        s3BtnTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        btnStep3Back      = Btn("Back", DT.TextSecondary, false);
        btnStartRepair    = Btn("Continue to repair", DT.SuccessGreen, true);
        btnRestartAsAdmin = Btn("Open as administrator", DT.WarningAmber, false);
        btnStep3Back.Dock      = DockStyle.Fill;
        btnStartRepair.Dock    = DockStyle.Fill;
        btnRestartAsAdmin.Dock = DockStyle.Fill;

        btnStep3Back.Click      += (_, _) => NavigateToStep(2);
        btnStartRepair.Click    += btnStartRepair_Click;
        btnRestartAsAdmin.Click += btnRestartAsAdmin_Click;
        btnStartRepair.Enabled    = false;
        btnRestartAsAdmin.Visible = false;

        s3BtnTlp.Controls.Add(btnStep3Back,      0, 0);
        s3BtnTlp.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 1, 0);
        s3BtnTlp.Controls.Add(btnRestartAsAdmin, 2, 0);
        s3BtnTlp.Controls.Add(btnStartRepair,    3, 0);
        t.Controls.Add(s3BtnTlp, 0, 6);

        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 7);
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 8);

        content.Controls.Add(t);
        return pnlStep3;
    }

    private Panel BuildStep4Panel()
    {
        pnlStep4 = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite, Visible = false };
        var content = AddWideMargins(pnlStep4);

        var t = MakeStepTlp(8);
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  9f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 90f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,246f));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);
        lblS4Title = new Label
        {
            Dock = DockStyle.Fill, Text = "Repair in progress",
            Font = new Font("Segoe UI", DT.FScreenTitleLg, FontStyle.Bold),
            ForeColor = DT.TextPrimary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS4Title, 0, 1);
        lblS4Sub = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Please keep this window open. DISM and SFC may take several minutes.",
            Font = new Font("Segoe UI", DT.FScreenSub), ForeColor = DT.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS4Sub, 0, 2);
        t.Controls.Add(MakeDividerCombo(), 0, 3);

        // Progress panel (styled, no GroupBox)
        _pnlProgress = new Panel { Dock = DockStyle.Fill, BackColor = DT.BlueCardBorder, Visible = false };
        var prgInner = new Panel { Dock = DockStyle.Fill, BackColor = DT.BlueCardBg, Margin = new Padding(1) };
        var prgTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            BackColor = DT.BlueCardBg,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = new Padding(DT.Sp12)
        };
        prgTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        prgTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
        prgTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
        prgTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
        prgTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 14f));
        prgTlp.Controls.Add(new Label
        {
            Dock = DockStyle.Fill, Text = "Progress",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = DT.PrimaryBlue
        }, 0, 0);
        _lblStepCounter = new Label
        {
            Dock = DockStyle.Fill, Text = "Step 0 of 8",
            Font = new Font("Segoe UI", 9f), ForeColor = DT.TextSecondary
        };
        _lblCurrentStep = new Label
        {
            Dock = DockStyle.Fill, Text = "Preparing...",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = DT.TextPrimary
        };
        _progressBar = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 8, Style = ProgressBarStyle.Continuous };
        prgTlp.Controls.Add(_lblStepCounter, 0, 1);
        prgTlp.Controls.Add(_lblCurrentStep, 0, 2);
        prgTlp.Controls.Add(_progressBar,    0, 3);
        prgInner.Controls.Add(prgTlp);
        _pnlProgress.Controls.Add(prgInner);
        t.Controls.Add(_pnlProgress, 0, 4);

        // Checklist label
        var chkHdrLbl = new Label
        {
            Dock = DockStyle.Fill, Text = "Repair checklist",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = DT.PrimaryBlue,
            TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(chkHdrLbl, 0, 5);

        // Checklist panel
        panelChecklistOuter = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        lblChecklistHeader  = new Label { Visible = false };
        panelChecklist      = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
        panelChecklistOuter.Controls.Add(lblChecklistHeader);
        panelChecklistOuter.Controls.Add(panelChecklist);
        t.Controls.Add(panelChecklistOuter, 0, 6);

        // Row 7 — Stop repair button (always visible during repair)
        btnCancelRepair = Btn("Stop repair", DT.DangerRed, false);
        btnCancelRepair.Dock    = DockStyle.Left;
        btnCancelRepair.Width   = 160;
        btnCancelRepair.Visible = false;
        btnCancelRepair.Click  += btnCancelRepair_Click;
        var cancelRow = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        cancelRow.Controls.Add(btnCancelRepair);
        t.Controls.Add(cancelRow, 0, 7);

        content.Controls.Add(t);
        return pnlStep4;
    }

    private Panel BuildStep5Panel()
    {
        pnlStep5 = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite, Visible = false };
        var content = AddWideMargins(pnlStep5);

        var t = MakeStepTlp(9);
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  9f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,108f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,  9f));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, DT.ActionButtonH));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);
        lblS5Title = new Label
        {
            Dock = DockStyle.Fill, Text = "Repair steps completed",
            Font = new Font("Segoe UI", DT.FScreenTitleLg, FontStyle.Bold),
            ForeColor = DT.TextPrimary, TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS5Title, 0, 1);
        lblS5Sub = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Restart your PC, then open Windows Update and check for updates.",
            Font = new Font("Segoe UI", DT.FScreenSub), ForeColor = DT.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        t.Controls.Add(lblS5Sub, 0, 2);
        t.Controls.Add(MakeDividerCombo(), 0, 3);

        // Outcome panel
        _pnlPostRepair = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
        var outTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            BackColor = Color.Transparent,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        outTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        outTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));
        outTlp.RowStyles.Add(new RowStyle(SizeType.Absolute,  1f));
        outTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        outTlp.Controls.Add(new Label
        {
            Dock = DockStyle.Fill, Text = "Outcome",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = DT.PrimaryBlue
        }, 0, 0);
        outTlp.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceBorder }, 0, 1);
        _lblPostRepairResult = new Label
        {
            Dock = DockStyle.Fill, Text = "",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = DT.SuccessGreen,
            TextAlign = ContentAlignment.MiddleLeft
        };
        outTlp.Controls.Add(_lblPostRepairResult, 0, 2);
        _pnlPostRepair.Controls.Add(outTlp);
        t.Controls.Add(_pnlPostRepair, 0, 4);

        lblS5Checklist = new Label
        {
            Dock = DockStyle.Fill,
            Text = "  Restart your PC  (required for changes to take effect)\r\n" +
                   "  Open Settings > Windows Update > Check for updates\r\n" +
                   "  Confirm whether previously failed updates now install\r\n" +
                   "  If updates still fail, open the log folder and share the latest report",
            Font = new Font("Segoe UI", 9.5f), ForeColor = DT.TextPrimary
        };
        t.Controls.Add(lblS5Checklist, 0, 5);

        t.Controls.Add(MakeDividerCombo(), 0, 6);

        // Buttons row
        var s5BtnTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        s5BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148f));
        s5BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        s5BtnTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80f));
        s5BtnTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        btnLogStep5 = Btn("Open log folder", DT.TextSecondary, false); btnLogStep5.Dock = DockStyle.Fill;
        btnExit     = Btn("Exit",            DT.TextSecondary, false); btnExit.Dock     = DockStyle.Fill;
        btnLogStep5.Click += btnOpenLog_Click;
        btnExit.Click     += btnExit_Click;

        s5BtnTlp.Controls.Add(btnLogStep5, 0, 0);
        s5BtnTlp.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 1, 0);
        s5BtnTlp.Controls.Add(btnExit, 2, 0);
        t.Controls.Add(s5BtnTlp, 0, 7);
        t.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 8);

        content.Controls.Add(t);
        return pnlStep5;
    }

    private Panel BuildHiddenCompat()
    {
        _grpDiagnosis       = new GroupBox { Visible = false };
        _lblDiagCause       = new Label { Visible = false };
        _lblDiagConfidence  = new Label { Visible = false };
        _lblDiagWarning     = new Label { Visible = false };
        _lblDiagEvidence    = new Label { Visible = false };
        _lblDiagSteps       = new Label { Visible = false };
        _lblDiagToolCanFix  = new Label { Visible = false };
        _lblDiagNeedsManual = new Label { Visible = false };
        _grpDiagnosis.Controls.Add(_lblDiagCause);
        _grpDiagnosis.Controls.Add(_lblDiagConfidence);
        _grpDiagnosis.Controls.Add(_lblDiagWarning);
        _grpDiagnosis.Controls.Add(_lblDiagEvidence);
        _grpDiagnosis.Controls.Add(_lblDiagSteps);
        _grpDiagnosis.Controls.Add(_lblDiagToolCanFix);
        _grpDiagnosis.Controls.Add(_lblDiagNeedsManual);
        var p = new Panel { Visible = false, Dock = DockStyle.Fill };
        p.Controls.Add(_grpDiagnosis);
        return p;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns a DockFill content panel whose Padding auto-centres content at max
    /// DT.ContentMaxWidth (1020px) with a minimum margin of DT.ContentMargin (40px).
    /// Works at any window width including maximised / full-screen.
    /// </summary>
    private static Panel AddWideMargins(Panel stepPanel)
    {
        var content = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        // Recalculate side padding so content stays centred at ContentMaxWidth
        void sync() {
            if (content.Width <= 0) return;
            int side = Math.Max(DT.ContentMargin, (content.Width - DT.ContentMaxWidth) / 2);
            if (content.Padding.Left != side)
                content.Padding = new Padding(side, 0, side, 0);
        }
        content.SizeChanged += (_, _) => sync();
        // Prime before first SizeChanged fires
        content.Padding = new Padding(DT.ContentMargin, 0, DT.ContentMargin, 0);
        stepPanel.Controls.Add(content);
        return content;
    }

    /// <summary>Creates an empty single-column vertical TLP for step content.</summary>
    private static TableLayoutPanel MakeStepTlp(int rowCount)
    {
        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rowCount,
            BackColor = DT.SurfaceWhite,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        return t;
    }

    /// <summary>3-column centering TLP: 50% | fixed | 50%</summary>
    private static TableLayoutPanel MakeCentering(int w, Color bg)
    {
        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
            BackColor = bg, CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  50f));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, w));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  50f));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        return t;
    }

    /// <summary>
    /// Combined 8px gap + 1px divider panel (2-row TLP).
    /// Use for dividers between sections in the step TLP.
    /// </summary>
    private static Panel MakeDividerCombo()
    {
        var inner = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = DT.SurfaceWhite, CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 8f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        inner.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 0, 0);
        inner.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceBorder }, 0, 1);
        return inner;
    }

    /// <summary>Flat button (DockStyle not set — caller sets Dock or position).</summary>
    private static Button Btn(string text, Color bg, bool primary)
    {
        return new Button
        {
            Text = text, Height = DT.ActionButtonH,
            FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White,
            Font = new Font("Segoe UI", DT.FButton, primary ? FontStyle.Bold : FontStyle.Regular),
            Cursor = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
    }

    /// <summary>
    /// Step 1 button row: returns a panel containing all 4 buttons.
    /// Initial state: btnScan + btnOpenLog visible; btnViewResults + btnScanAgain hidden.
    /// MainForm.cs ApplyScanStateUI() toggles visibility per scan state.
    /// </summary>
    private static Panel MakeButtonRowPanel(
        out Button scan, out Button openLog, out Button viewResults, out Button scanAgain)
    {
        var holder = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };

        // 4-column TLP: scan | viewResults+scanAgain group | spacer | openLog
        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1,
            BackColor = DT.SurfaceWhite, CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220f)); // btnScan
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176f)); // btnViewResults
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148f)); // btnScanAgain
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));  // spacer
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148f)); // btnOpenLog
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        scan         = Btn("Start safe scan",  DT.PrimaryBlue, true);  scan.Dock  = DockStyle.Fill;
        viewResults  = Btn("View results",     DT.PrimaryBlue, true);  viewResults.Dock = DockStyle.Fill;
        scanAgain    = Btn("Scan again",       DT.TextSecondary,false); scanAgain.Dock = DockStyle.Fill;
        openLog      = Btn("Open log folder",  DT.TextSecondary,false); openLog.Dock = DockStyle.Fill;

        viewResults.Visible = false;
        scanAgain.Visible   = false;

        tbl.Controls.Add(scan,        0, 0);
        tbl.Controls.Add(viewResults, 1, 0);
        tbl.Controls.Add(scanAgain,   2, 0);
        tbl.Controls.Add(new Panel { BackColor = DT.SurfaceWhite }, 3, 0);
        tbl.Controls.Add(openLog,     4, 0);

        holder.Controls.Add(tbl);
        return holder;
    }

    /// <summary>
    /// Mini status card with 3-row TLP: [3px accent] [28px key] [fill bold value].
    /// </summary>
    private static Label MakeMiniCard(TableLayoutPanel tlp, int col, string key)
    {
        var outer = new Panel
        {
            Dock = DockStyle.Fill, BackColor = DT.CardBorderStrong, Padding = new Padding(1),
            Margin = new Padding(0, 0, col < 3 ? DT.Sp12 : 0, 0)
        };
        var inner = new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceWhite };
        var innerTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            BackColor = DT.SurfaceWhite, CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        innerTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        innerTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 3f));
        innerTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        innerTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var accent = new Panel { Dock = DockStyle.Fill, BackColor = DT.PrimaryBlue };
        var keyLbl = new Label
        {
            Dock = DockStyle.Fill, Text = key,
            Font = new Font("Segoe UI", DT.FCardBody), ForeColor = DT.TextMuted,
            TextAlign = ContentAlignment.BottomLeft, Padding = new Padding(DT.Sp12, 0, 0, 2)
        };
        var valLbl = new Label
        {
            Dock = DockStyle.Fill, Text = "—",
            Font = new Font("Segoe UI", DT.FMiniCardValue, FontStyle.Bold),
            ForeColor = DT.TextPrimary, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(DT.Sp12, 0, 0, 0)
        };
        innerTlp.Controls.Add(accent, 0, 0);
        innerTlp.Controls.Add(keyLbl, 0, 1);
        innerTlp.Controls.Add(valLbl, 0, 2);
        inner.Controls.Add(innerTlp);
        outer.Controls.Add(inner);
        tlp.Controls.Add(outer, col, 0);
        return valLbl;
    }

    /// <summary>
    /// Screenshot-style result card: colored tint + 1px border + centered icon + 4-row TLP content.
    /// </summary>
    private static (Panel border, Label titleLbl, Label bodyLbl, Label subLbl) BuildResultCard(
        string titleText, string bodyText, string subText,
        Color cardBg, Color cardBorder, Color iconBg, Color iconFg, string iconGlyph)
    {
        var borderPanel = new Panel
        {
            Dock = DockStyle.Fill, BackColor = cardBorder,
            Padding = new Padding(1), Margin = Padding.Empty
        };
        var card = new Panel { Dock = DockStyle.Fill, BackColor = cardBg };
        borderPanel.Controls.Add(card);

        var cardTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            BackColor = cardBg, CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        cardTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        cardTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 72f));
        cardTlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        cardTlp.RowStyles.Add(new RowStyle(SizeType.Percent,  55f));
        cardTlp.RowStyles.Add(new RowStyle(SizeType.Percent,  45f));

        // Icon row with 3-col centering TLP
        var iconTlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
            BackColor = cardBg, CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = new Padding(0, 14, 0, 14), Margin = Padding.Empty
        };
        iconTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        iconTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44f));
        iconTlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        iconTlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        var iconCircle = new Panel { Dock = DockStyle.Fill, BackColor = iconBg };
        iconCircle.Controls.Add(new Label
        {
            Text = iconGlyph, Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = iconFg, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter
        });
        iconTlp.Controls.Add(new Panel { BackColor = cardBg }, 0, 0);
        iconTlp.Controls.Add(iconCircle, 1, 0);
        iconTlp.Controls.Add(new Panel { BackColor = cardBg }, 2, 0);

        var titleLbl = new Label
        {
            Dock = DockStyle.Fill, Text = titleText,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = DT.TextMuted, BackColor = cardBg,
            TextAlign = ContentAlignment.BottomLeft,
            Padding = new Padding(DT.Sp12, 0, DT.Sp8, 4)
        };
        var bodyLbl = new Label
        {
            Dock = DockStyle.Fill, Text = bodyText,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = DT.TextPrimary, BackColor = cardBg,
            TextAlign = ContentAlignment.TopLeft,
            Padding = new Padding(DT.Sp12, DT.Sp8, DT.Sp8, 0)
        };
        var subLbl = new Label
        {
            Dock = DockStyle.Fill, Text = subText,
            Font = new Font("Segoe UI", DT.FCardBody),
            ForeColor = DT.TextSecondary, BackColor = cardBg,
            TextAlign = ContentAlignment.TopLeft,
            Padding = new Padding(DT.Sp12, DT.Sp4, DT.Sp8, DT.Sp8)
        };

        cardTlp.Controls.Add(iconTlp,  0, 0);
        cardTlp.Controls.Add(titleLbl, 0, 1);
        cardTlp.Controls.Add(bodyLbl,  0, 2);
        cardTlp.Controls.Add(subLbl,   0, 3);
        card.Controls.Add(cardTlp);

        return (borderPanel, titleLbl, bodyLbl, subLbl);
    }

    private static (Label k, Label v) AddSumRow(Panel p, string key, ref int row)
    {
        int top = row * 18; row++;
        var k = new Label { Text = key, AutoSize = false, Size = new Size(140,16), Left=0,   Top=top };
        var v = new Label { Text = "—", AutoSize = false, Size = new Size(220,16), Left=144, Top=top };
        p.Controls.Add(k); p.Controls.Add(v);
        return (k, v);
    }

    private static void BuildWillDoCard(Panel card, string title, string list,
        Color accent, Color text, out Label listLbl)
    {
        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3,
            BackColor = Color.Transparent,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = Padding.Empty, Margin = Padding.Empty
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 4f));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute,  1f));
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var ap = new Panel { Dock = DockStyle.Fill, BackColor = accent };
        tbl.Controls.Add(ap, 0, 0);
        tbl.SetRowSpan(ap, 3);

        tbl.Controls.Add(new Label
        {
            Dock = DockStyle.Fill, Text = title,
            Font = new Font("Segoe UI", DT.FCardTitle + 0.5f, FontStyle.Bold),
            ForeColor = text, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(DT.Sp12, 0, 0, 0)
        }, 1, 0);
        tbl.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = DT.SurfaceBorder }, 1, 1);
        listLbl = new Label
        {
            Dock = DockStyle.Fill, Text = list,
            Font = new Font("Segoe UI", 9.5f), ForeColor = text,
            Padding = new Padding(DT.Sp12, DT.Sp8, DT.Sp8, DT.Sp8)
        };
        tbl.Controls.Add(listLbl, 1, 2);
        card.Controls.Add(tbl);
    }

    private static bool IsFontAvailable(string name)
    {
        try { using var f = new Font(name, 8.5f); return f.Name == name; }
        catch { return false; }
    }

    private static Icon CreateBicuistIcon()
    {
        try
        {
            using var bmp = new Bitmap(32, 32);
            using var g   = Graphics.FromImage(bmp);
            g.Clear(DT.HeaderBlue);
            using var b = new SolidBrush(Color.White);
            using var f = new Font("Segoe UI", 14f, FontStyle.Bold);
            g.DrawString("B", f, b, 5f, 3f);
            return Icon.FromHandle(bmp.GetHicon());
        }
        catch { return SystemIcons.Application; }
    }
}