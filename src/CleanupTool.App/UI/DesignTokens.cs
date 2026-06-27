namespace CleanupTool.UI;

/// <summary>
/// Bicuist design system tokens — screenshot-visual build.
///
/// All colors, spacing, font sizes, and layout dimensions live here.
/// Reference these constants everywhere instead of scattering magic numbers.
///
/// Rules:
///   - No external assets, icons, or images.
///   - No third-party UI controls.
///   - Standard WinForms only (Panel, Label, Button, TableLayoutPanel, etc.).
///   - Use DT.* throughout Designer.cs and MainForm.cs.
/// </summary>
internal static class DT
{
    // ── Core palette ──────────────────────────────────────────────────────────
    /// <summary>Main window / step panel background.</summary>
    public static Color AppBackground    { get; } = Hex("#F3F6FB");
    /// <summary>White surface used for main content panels and step panels.</summary>
    public static Color SurfaceWhite     { get; } = Hex("#FFFFFF");
    /// <summary>Subtle border for the white surface / stepper separator.</summary>
    public static Color SurfaceBorder    { get; } = Hex("#E8EEF8");
    /// <summary>Header bar fill — vivid blue (Tailwind Blue-700).</summary>
    public static Color HeaderBlue       { get; } = Hex("#1D4ED8");
    /// <summary>Hover / darker shade of header.</summary>
    public static Color HeaderBlueDark   { get; } = Hex("#1E40AF");
    /// <summary>Primary action buttons, active step badge, card accent.</summary>
    public static Color PrimaryBlue      { get; } = Hex("#2563EB");
    /// <summary>Hover state for primary buttons.</summary>
    public static Color PrimaryBlueHover { get; } = Hex("#1D4ED8");
    /// <summary>Success states, completed step badge, positive values.</summary>
    public static Color SuccessGreen     { get; } = Hex("#1F9D55");
    /// <summary>Caution / warning text and accents.</summary>
    public static Color WarningAmber     { get; } = Hex("#B7791F");
    /// <summary>Errors, failed states, admin-required text.</summary>
    public static Color DangerRed        { get; } = Hex("#C2410C");
    /// <summary>Main body text.</summary>
    public static Color TextPrimary      { get; } = Hex("#1F2937");
    /// <summary>Secondary / descriptive text.</summary>
    public static Color TextSecondary    { get; } = Hex("#667085");
    /// <summary>Placeholder / muted labels (mini card keys, subtitles).</summary>
    public static Color TextMuted        { get; } = Hex("#98A2B3");
    /// <summary>Dividers, inactive step rings.</summary>
    public static Color Border           { get; } = Hex("#D9E2F0");
    /// <summary>Stronger card border for elevated content.</summary>
    public static Color CardBorderStrong { get; } = Hex("#B8C8E4");
    /// <summary>Card and panel backgrounds.</summary>
    public static Color CardWhite        { get; } = Hex("#FFFFFF");
    /// <summary>Soft blue tint for scanning overlay, soft highlights.</summary>
    public static Color SoftBlue         { get; } = Hex("#EAF2FF");
    /// <summary>Soft green tint for "will do" card.</summary>
    public static Color SoftGreen        { get; } = Hex("#EAF8F0");
    /// <summary>Soft amber tint for caution notes.</summary>
    public static Color SoftAmber        { get; } = Hex("#FFF7E6");
    /// <summary>Technical log panel background (terminal style).</summary>
    public static Color LogBackground    { get; } = Hex("#111827");
    /// <summary>Technical log text.</summary>
    public static Color LogText          { get; } = Hex("#E5E7EB");

    // ── Named header colors ───────────────────────────────────────────────────
    /// <summary>Header subtitle text.</summary>
    public static Color HdrSubColor      { get; } = Hex("#9BBEE8");
    /// <summary>Build stamp text in header.</summary>
    public static Color BuildStampColor  { get; } = Hex("#648CC3");

    // ── Log toggle bar colors ─────────────────────────────────────────────────
    /// <summary>Log toggle bar background.</summary>
    public static Color LogToggleBg      { get; } = Hex("#DCE2EE");
    /// <summary>Log toggle bar label text.</summary>
    public static Color LogToggleText    { get; } = Hex("#324173");

    // ── Will-do card colors ───────────────────────────────────────────────────
    /// <summary>Will-do card text (dark green).</summary>
    public static Color WillDoText       { get; } = Hex("#005800");

    // ── Result card tint backgrounds and borders ──────────────────────────────
    /// <summary>Blue-tinted card background (MAIN FINDING, RECOMMENDED).</summary>
    public static Color BlueCardBg       { get; } = Hex("#EFF4FF");
    /// <summary>Blue card border.</summary>
    public static Color BlueCardBorder   { get; } = Hex("#BDD0F8");
    /// <summary>Blue card icon circle background.</summary>
    public static Color BlueCardIconBg   { get; } = Hex("#C8D9F8");
    /// <summary>Green-tinted card background (WHAT IT MEANS).</summary>
    public static Color GreenCardBg      { get; } = Hex("#F0FAF3");
    /// <summary>Green card border.</summary>
    public static Color GreenCardBorder  { get; } = Hex("#A0D5B0");
    /// <summary>Green card icon circle background.</summary>
    public static Color GreenCardIconBg  { get; } = Hex("#B8E4C8");
    /// <summary>Amber-tinted card background (CONFIDENCE).</summary>
    public static Color AmberCardBg      { get; } = Hex("#FFFCEF");
    /// <summary>Amber card border.</summary>
    public static Color AmberCardBorder  { get; } = Hex("#E2CF70");
    /// <summary>Amber card icon circle background.</summary>
    public static Color AmberCardIconBg  { get; } = Hex("#F0DC80");

    // ── Info / note bar ───────────────────────────────────────────────────────
    /// <summary>Info bar background (below result cards).</summary>
    public static Color InfoBarBg        { get; } = Hex("#EFF4FF");
    /// <summary>Info bar border.</summary>
    public static Color InfoBarBorder    { get; } = Hex("#BDD0F8");
    /// <summary>Info bar icon circle.</summary>
    public static Color InfoIconBg       { get; } = Hex("#1664D9");

    // ── Spacing ────────────────────────────────────────────────────────────────
    public const int Sp4  = 4;
    public const int Sp8  = 8;
    public const int Sp12 = 12;
    public const int Sp16 = 16;
    public const int Sp20 = 20;
    public const int Sp24 = 24;
    public const int Sp32 = 32;
    public const int Sp40 = 40;

    // ── Font sizes ─────────────────────────────────────────────────────────────
    public const float FHeaderTitle    = 28f;   // header product name (was 26f)
    public const float FHeaderSub      = 11.5f; // header subtitle (was 10.5f)
    public const float FStepLabel      = 9f;
    public const float FScreenTitle    = 22f;   // kept for compat
    public const float FScreenTitleLg  = 26f;   // large screen title (screenshot style)
    public const float FScreenSub      = 10.5f; // screen subtitle (was 10f)
    public const float FCardTitle      = 10f;
    public const float FCardBody       = 9f;
    public const float FButton         = 10f;
    public const float FMiniCardValue  = 13f;   // larger mini card values (was 10f)

    // ── Window / row sizes ─────────────────────────────────────────────────────
    /// <summary>Default window width.</summary>
    public const int WinW    = 1100;
    /// <summary>Default window height.</summary>
    public const int WinH    = 760;
    /// <summary>Minimum window width.</summary>
    public const int MinW    = 980;
    /// <summary>Minimum window height.</summary>
    public const int MinH    = 740;
    /// <summary>Header row height — taller for screenshot-style branding.</summary>
    public const int HdrH    = 120;
    /// <summary>Stepper row height.</summary>
    public const int StepH   = 64;
    /// <summary>Admin banner row height (0 when admin, 34 when not).</summary>
    public const int BannerH = 34;
    /// <summary>Log toggle bar height.</summary>
    public const int LogTogH = 34;
    /// <summary>Expanded log body height.</summary>
    public const int LogExpH = 170;

    // ── Content layout ─────────────────────────────────────────────────────────
    /// <summary>Left/right margin for wide content surface (minimum).</summary>
    public const int ContentMargin = 40;
    /// <summary>Maximum content width — content is centred within this at wider windows.</summary>
    public const int ContentMaxWidth = WinW - 2 * ContentMargin; // 1020
    /// <summary>Gap between result cards in Step 2.</summary>
    public const int CardGap = 20;
    /// <summary>Height of Step 2 result cards.</summary>
    public const int ResultCardH = 220;
    /// <summary>Taller action button height.</summary>
    public const int ActionButtonH = 46;
    /// <summary>Content card width for old helper compat.</summary>
    public const int CardW = 900;
    /// <summary>Content card width for Option-B (Phase 4 reserved).</summary>
    public const int ContentCardW = 860;
    /// <summary>Action bar height (Phase 4 reserved).</summary>
    public const int ActionBarH = 64;

    // ── Old card heights (kept for any helper compat) ─────────────────────────
    public const int S1H   = 420;
    public const int S2H   = 500;
    public const int S3H   = 500;
    public const int S4H   = 500;
    public const int S5H   = 420;

    // ── Helper ────────────────────────────────────────────────────────────────
    private static Color Hex(string h)
    {
        h = h.TrimStart('#');
        return Color.FromArgb(
            Convert.ToInt32(h[0..2], 16),
            Convert.ToInt32(h[2..4], 16),
            Convert.ToInt32(h[4..6], 16));
    }
}