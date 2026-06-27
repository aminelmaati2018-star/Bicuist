using CleanupTool.Activation;
using CleanupTool.UI;
using Microsoft.Extensions.Options;
using CleanupTool.Configuration;

namespace CleanupTool;

/// <summary>
/// Activation doorway — shown before Bicuist opens on PCs with no licence for this machine.
///
/// Per-PC lifetime access: one partner app install on the user's phone unlocks this PC.
/// Moving the tool to another PC requires completing one partner offer on that PC too.
///
/// Layout (680 × 600 fixed):
///   ┌──────────────────────────────────────────────┐
///   │  [blue header]                               │  80px
///   ├──────────────────────────────────────────────┤
///   │  Welcome + monetization explanation          │
///   │  PC identifier                               │
///   ├──────────────────────────────────────────────┤
///   │  ┌──────────┐  Scan the QR code,              │
///   │  │  QR 200  │  or open the link in your phone│
///   │  └──────────┘  [link] [Copy link]            │
///   ├──────────────────────────────────────────────┤
///   │  ● live status (SSE from activation server)  │
///   └──────────────────────────────────────────────┘
/// </summary>
internal sealed class ActivationForm : Form
{
    private readonly Label      _pcIdLabel;
    private readonly PictureBox _qrBox;
    private readonly Label      _linkLabel;
    private readonly Button     _copyLinkBtn;
    private readonly Label      _statusLabel;
    private readonly Panel      _statusBar;

    private readonly IActivationService _activation;
    private readonly ILicenseService _license;
    private readonly ActivationOptions _options;

    private string _sessionId     = "";
    private string _activationUrl = "";
    private CancellationTokenSource? _sseCts;
    private System.Windows.Forms.Timer? _pollTimer;
    private bool _interactive;
    private bool _activationComplete;

    private static readonly HashSet<string> SuccessStatuses =
        ["confirmed", "unlocked", "grace_unlock"];

    public ActivationForm(IActivationService activation, ILicenseService license, IOptions<ActivationOptions> options)
    {
        _activation = activation;
        _license = license;
        _options = options.Value;

        Text            = AppInfo.AppName;
        ClientSize      = new Size(680, 600);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox     = false;
        StartPosition   = FormStartPosition.CenterScreen;
        BackColor       = DT.SurfaceWhite;
        Font            = new Font("Segoe UI", 9.5f);
        Icon            = CreateIcon();

        const int bodyY = 80;

        // ── Header ───────────────────────────────────────────────────────────
        var header = new Panel { Bounds = new Rectangle(0, 0, 680, 80), BackColor = DT.HeaderBlue };

        var logoCircle = new Panel { Bounds = new Rectangle(DT.Sp40, 14, 52, 52), BackColor = DT.PrimaryBlue };
        logoCircle.Controls.Add(new Label
        {
            Text = "B", Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            ForeColor = Color.White, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter
        });
        header.Controls.Add(logoCircle);
        header.Controls.Add(new Label
        {
            Text = AppInfo.AppName,
            Bounds = new Rectangle(DT.Sp40 + 66, 10, 420, 42),
            Font = new Font("Segoe UI", DT.FHeaderTitle, FontStyle.Bold),
            ForeColor = Color.White, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        });
        header.Controls.Add(new Label
        {
            Text = AppInfo.AppSubtitle,
            Bounds = new Rectangle(DT.Sp40 + 66, 52, 420, 22),
            Font = new Font("Segoe UI", DT.FHeaderSub),
            ForeColor = DT.HdrSubColor, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        });
        Controls.Add(header);

        // ── Welcome + monetization explanation ───────────────────────────────
        Controls.Add(new Label
        {
            Text      = "Welcome to Bicuist",
            Bounds    = new Rectangle(DT.Sp40, bodyY + 20, 600, 32),
            Font      = new Font("Segoe UI", 17f, FontStyle.Bold),
            ForeColor = DT.TextPrimary, BackColor = DT.SurfaceWhite
        });

        Controls.Add(new Label
        {
            Text =
                "Bicuist is free to download. Each PC gets lifetime access after one partner app " +
                "install on your phone, or a one-time payment when partner apps are not available " +
                "in your region. This licence is locked to this PC only.",
            Bounds    = new Rectangle(DT.Sp40, bodyY + 56, 600, 66),
            Font      = new Font("Segoe UI", 9.75f),
            ForeColor = DT.TextSecondary, BackColor = DT.SurfaceWhite
        });

        _pcIdLabel = new Label
        {
            Text      = "This PC: identifying\u2026",
            Bounds    = new Rectangle(DT.Sp40, bodyY + 126, 600, 22),
            Font      = new Font("Consolas", 9.5f),
            ForeColor = DT.TextMuted, BackColor = DT.SurfaceWhite
        };
        Controls.Add(_pcIdLabel);

        Controls.Add(new Panel
        {
            Bounds    = new Rectangle(DT.Sp40, bodyY + 158, 600, 1),
            BackColor = DT.SurfaceBorder
        });

        // ── QR + phone instructions ──────────────────────────────────────────
        const int qrY = bodyY + 176;

        _qrBox = new PictureBox
        {
            Bounds      = new Rectangle(DT.Sp40, qrY, 200, 200),
            SizeMode    = PictureBoxSizeMode.Zoom,
            BackColor   = DT.SurfaceWhite,
            BorderStyle = BorderStyle.None,
            Image       = MakePlaceholderBitmap(200)
        };
        Controls.Add(_qrBox);

        int rx = DT.Sp40 + 200 + 24;
        int rw = 680 - rx - DT.Sp40;

        Controls.Add(new Label
        {
            Text      = "Scan the QR code,",
            Bounds    = new Rectangle(rx, qrY, rw, 28),
            Font      = new Font("Segoe UI", 11f),
            ForeColor = DT.TextPrimary, BackColor = DT.SurfaceWhite
        });

        Controls.Add(new Label
        {
            Text      = ActivationStatusMessages.OpenLinkInPhonePhrase + ".",
            Bounds    = new Rectangle(rx, qrY + 30, rw, 28),
            Font      = new Font("Segoe UI", 11f),
            ForeColor = DT.TextPrimary, BackColor = DT.SurfaceWhite
        });

        Controls.Add(new Label
        {
            Text      = "You can also copy the link below and share it to your phone.",
            Bounds    = new Rectangle(rx, qrY + 64, rw, 40),
            Font      = new Font("Segoe UI", 9.25f),
            ForeColor = DT.TextSecondary, BackColor = DT.SurfaceWhite
        });

        _linkLabel = new Label
        {
            Text         = "",
            Bounds       = new Rectangle(rx, qrY + 108, rw, 36),
            Font         = new Font("Segoe UI", 9.5f, FontStyle.Underline),
            ForeColor    = DT.PrimaryBlue, BackColor = DT.SurfaceWhite,
            Cursor       = Cursors.Hand,
            AutoEllipsis = true
        };
        _linkLabel.Click += (_, _) => OpenLink();
        Controls.Add(_linkLabel);

        _copyLinkBtn = new Button
        {
            Text      = "Copy link",
            Bounds    = new Rectangle(rx, qrY + 152, 120, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = DT.PrimaryBlue,
            ForeColor = Color.White,
            Font      = new Font("Segoe UI", 9.5f),
            Cursor    = Cursors.Hand
        };
        _copyLinkBtn.FlatAppearance.BorderSize = 0;
        _copyLinkBtn.Enabled = false;
        _copyLinkBtn.Click += (_, _) => CopyLink();
        Controls.Add(_copyLinkBtn);

        // ── Status bar ───────────────────────────────────────────────────────
        Controls.Add(new Panel
        {
            Bounds    = new Rectangle(0, 554, 680, 1),
            BackColor = DT.SurfaceBorder
        });

        _statusBar = new Panel
        {
            Bounds    = new Rectangle(0, 555, 680, 45),
            BackColor = DT.SoftBlue
        };
        _statusLabel = new Label
        {
            Text      = "  Preparing activation\u2026",
            Bounds    = new Rectangle(DT.Sp24, 0, 636, 45),
            Font      = new Font("Segoe UI", 10f),
            ForeColor = DT.PrimaryBlue, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _statusBar.Controls.Add(_statusLabel);
        Controls.Add(_statusBar);

        Shown  += ActivationForm_Shown;
        Closed += ActivationForm_Closed;
        FormClosing += ActivationForm_FormClosing;
    }

    private void ActivationForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_activationComplete || _license.IsActivated())
            DialogResult = DialogResult.OK;
    }

    private void ActivationForm_Shown(object? sender, EventArgs e)
    {
        Shown -= ActivationForm_Shown;
        BeginActivationSession();
    }

    private void SetInteractive(bool on)
    {
        _interactive = on;
        _copyLinkBtn.Enabled = on && !string.IsNullOrEmpty(_activationUrl);
        if (on)
        {
            StartupReadySignal.MarkReady();
            StartupLog.Write("ActivationForm interactive");
        }
    }

    private void BeginActivationSession()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                BeginInvoke(() => SetStatus(new SessionStatusResponse { Status = "starting" }));

                var pcId = _license.PcId;
                BeginInvoke(() => _pcIdLabel.Text = $"This PC: {pcId}");

                var session = await _activation.StartSessionAsync(pcId).ConfigureAwait(false);
                if (session == null || string.IsNullOrEmpty(session.SessionId))
                {
                    BeginInvoke(() =>
                    {
                        SetStatus(new SessionStatusResponse { Status = "error" });
                        SetInteractive(true);
                    });
                    return;
                }

                _sessionId = session.SessionId;
                _activationUrl = session.ActivationUrl;

                BeginInvoke(() =>
                {
                    _linkLabel.Text = _activationUrl;
                    _copyLinkBtn.Enabled = !string.IsNullOrEmpty(_activationUrl);
                });

                try
                {
                    var bmp = _activation.GenerateQrCode(_activationUrl);
                    BeginInvoke(() =>
                    {
                        _qrBox.Image?.Dispose();
                        _qrBox.Image = bmp;
                    });
                }
                catch { /* placeholder stays */ }

                BeginInvoke(() =>
                {
                    SetStatus(new SessionStatusResponse { Status = "pending" });
                    StartSseListener();
                    SetInteractive(true);
                });
            }
            catch
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(() =>
                    {
                        SetStatus(new SessionStatusResponse { Status = "error" });
                        SetInteractive(true);
                    });
            }
        });
    }

    private void StartSseListener()
    {
        _sseCts?.Cancel();
        _sseCts?.Dispose();
        _sseCts = new CancellationTokenSource();
        _sseCts.CancelAfter(_options.SessionTimeoutMs);
        _ = Task.Run(() => RunSseAsync(_sseCts.Token));

        _pollTimer?.Stop();
        _pollTimer?.Dispose();
        _pollTimer = new System.Windows.Forms.Timer { Interval = 2500 };
        _pollTimer.Tick += (_, _) => _ = PollStatusAsync();
        _pollTimer.Start();
    }

    private async Task PollStatusAsync()
    {
        if (_activationComplete || string.IsNullOrEmpty(_sessionId)) return;

        try
        {
            var evt = await _activation.GetSessionStatusAsync(_sessionId).ConfigureAwait(false);
            if (evt == null) return;
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(() => HandleStatusEvent(evt));
        }
        catch
        {
            /* ignore poll errors */
        }
    }

    private async Task RunSseAsync(CancellationToken ct)
    {
        try
        {
            await _activation.ListenForActivationAsync(
                _sessionId,
                evt => {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke(() => HandleStatusEvent(evt));
                },
                ct);

            if (!ct.IsCancellationRequested && !IsDisposed)
                BeginInvoke(() => SetStatus(new SessionStatusResponse { Status = "timeout" }));
        }
        catch (OperationCanceledException)
        {
            if (!IsDisposed && IsHandleCreated)
                BeginInvoke(() => SetStatus(new SessionStatusResponse { Status = "timeout" }));
        }
        catch
        {
            if (!IsDisposed && IsHandleCreated)
                BeginInvoke(() => SetStatus(new SessionStatusResponse { Status = "error" }));
        }
    }

    private void HandleStatusEvent(SessionStatusResponse evt)
    {
        SetStatus(evt);

        var status = (evt.Status ?? "pending").ToLowerInvariant();
        if (status != "confirmed") return;

        if (string.IsNullOrEmpty(evt.LicenseToken) || string.IsNullOrEmpty(evt.Signature)
            || string.IsNullOrEmpty(evt.ActivatedAt))
            return;

        CompleteActivation(evt);
    }

    private void CompleteActivation(SessionStatusResponse evt)
    {
        if (_activationComplete) return;
        _activationComplete = true;

        _pollTimer?.Stop();
        _sseCts?.Cancel();

        _license.SaveActivation(
            licenseToken: evt.LicenseToken ?? "",
            signature:    evt.Signature    ?? "",
            activatedAtIso: evt.ActivatedAt ?? "");

        if (!_license.IsActivated())
        {
            _activationComplete = false;
            SetStatus(new SessionStatusResponse
            {
                Status = "error",
                Message = "Activation succeeded online but could not be saved on this PC. Check disk space and try again."
            });
            return;
        }

        SetStatus(new SessionStatusResponse
        {
            Status = "unlocked",
            Message = evt.Message
        });

        DialogResult = DialogResult.OK;
        Close();
    }

    private void SetStatus(SessionStatusResponse evt)
    {
        var status = (evt.Status ?? "pending").ToLowerInvariant();
        _statusLabel.Text = "  " + ActivationStatusMessages.Resolve(evt);

        if (SuccessStatuses.Contains(status))
        {
            _statusLabel.ForeColor = DT.SuccessGreen;
            _statusBar.BackColor   = DT.SoftGreen;
        }
        else if (status is "error" or "timeout")
        {
            _statusLabel.ForeColor = DT.DangerRed;
            _statusBar.BackColor   = DT.SoftAmber;
        }
        else
        {
            _statusLabel.ForeColor = DT.PrimaryBlue;
            _statusBar.BackColor   = DT.SoftBlue;
        }
    }

    private void OpenLink()
    {
        if (!_interactive || string.IsNullOrEmpty(_activationUrl)) return;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                { FileName = _activationUrl, UseShellExecute = true });
        }
        catch { /* best effort */ }
    }

    private void CopyLink()
    {
        if (!_interactive || string.IsNullOrEmpty(_activationUrl)) return;
        try
        {
            Clipboard.SetText(_activationUrl);
            string original = _copyLinkBtn.Text;
            _copyLinkBtn.Text = "Copied!";
            _copyLinkBtn.BackColor = DT.SuccessGreen;
            var timer = new System.Windows.Forms.Timer { Interval = 1800 };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                timer.Dispose();
                if (!IsDisposed)
                {
                    _copyLinkBtn.Text = original;
                    _copyLinkBtn.BackColor = DT.PrimaryBlue;
                }
            };
            timer.Start();
        }
        catch { /* best effort */ }
    }

    private void ActivationForm_Closed(object? sender, EventArgs e)
    {
        _pollTimer?.Stop();
        _pollTimer?.Dispose();
        _pollTimer = null;
        _sseCts?.Cancel();
        _sseCts?.Dispose();
    }

    private static Bitmap MakePlaceholderBitmap(int size)
    {
        var bmp = new Bitmap(size, size);
        using var g  = Graphics.FromImage(bmp);
        using var bg = new SolidBrush(Color.FromArgb(0xF0, 0xF0, 0xF0));
        using var fg = new SolidBrush(Color.FromArgb(0xD0, 0xD0, 0xD0));
        g.FillRectangle(bg, 0, 0, size, size);
        int tile = 20;
        for (int y = 0; y < size / tile; y++)
            for (int x = 0; x < size / tile; x++)
            if ((x + y) % 2 == 0)
                g.FillRectangle(fg, x * tile, y * tile, tile, tile);
        using var font = new Font("Segoe UI", 9f);
        using var tb   = new SolidBrush(Color.FromArgb(0x88, 0x88, 0x88));
        var sf = new StringFormat
        {
            Alignment     = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString("QR loading\u2026", font, tb,
                     new RectangleF(0, 0, size, size), sf);
        return bmp;
    }

    private static Icon CreateIcon()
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
