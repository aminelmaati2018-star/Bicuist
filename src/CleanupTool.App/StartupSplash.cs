namespace CleanupTool;



/// <summary>Shown immediately on launch while the app host initializes.</summary>

internal sealed class StartupSplash : Form

{

    private readonly Label _statusLabel;

    private readonly System.Windows.Forms.Timer _animTimer;

    private int _pulse;



    public StartupSplash()

    {

        FormBorderStyle = FormBorderStyle.FixedDialog;

        ControlBox = true;

        ShowInTaskbar = true;

        StartPosition = FormStartPosition.CenterScreen;

        ClientSize = new Size(380, 130);

        BackColor = UI.DT.HeaderBlue;

        Text = AppInfo.AppName;



        Controls.Add(new Label

        {

            Text = AppInfo.AppName,

            Bounds = new Rectangle(0, 28, 380, 32),

            Font = new Font("Segoe UI", 16f, FontStyle.Bold),

            ForeColor = Color.White,

            TextAlign = ContentAlignment.MiddleCenter

        });



        _statusLabel = new Label

        {

            Text = "Starting…",

            Bounds = new Rectangle(0, 68, 380, 24),

            Font = new Font("Segoe UI", 10f),

            ForeColor = Color.FromArgb(0x9B, 0xBE, 0xE8),

            TextAlign = ContentAlignment.MiddleCenter

        };

        Controls.Add(_statusLabel);



        Controls.Add(new Label

        {

            Text = "You can close this window to cancel.",

            Bounds = new Rectangle(20, 96, 340, 20),

            Font = new Font("Segoe UI", 8.5f),

            ForeColor = Color.FromArgb(0x9B, 0xBE, 0xE8),

            TextAlign = ContentAlignment.MiddleCenter

        });



        _animTimer = new System.Windows.Forms.Timer { Interval = 450 };

        _animTimer.Tick += (_, _) =>

        {

            _pulse = (_pulse + 1) % 4;

            if (_statusLabel.Text.StartsWith("Starting", StringComparison.Ordinal))

                _statusLabel.Text = "Starting" + new string('.', _pulse);

        };

        _animTimer.Start();

    }



    internal void SetStatus(string text)

    {

        if (IsDisposed)

            return;



        _statusLabel.Text = text;

        Refresh();

    }



    protected override void Dispose(bool disposing)

    {

        if (disposing)

            _animTimer.Dispose();

        base.Dispose(disposing);

    }

}

