namespace Rombadil;

/// <summary>Retro Tom Bombadil color palette (Boot Gold, Royal Violet, Bright Blue Jacket, Hat Umber) and 10-foot metrics.</summary>
public static class RombadilTheme
{
    public const float ButtonHeight = 46f;
    public const float CompactButtonHeight = 38f;
    public const float OptionRowHeight = 48f;
    public const float ControlRowHeight = 44f;
    public const float TabHeight = 38f;

    public const int TitleSize = 28;
    public const int HeadingSize = 24;
    public const int ButtonTextSize = 17;
    public const int BodyTextSize = 16;
    public const int PillTextSize = 15;
    public const int MetaTextSize = 14;
    public const int SectionTextSize = 14;

    // Deep Midnight Plum & Royal Violet (evoking Icon.png #B814FF sky, softened for comfortable couch viewing).
    public static readonly Vec4 VoidBg = (0.071f, 0.031f, 0.129f, 1.00f);
    public static readonly Vec4 PauseScrim = (0.047f, 0.020f, 0.086f, 0.84f);
    public static readonly Vec4 BridgeScrim = (0.047f, 0.020f, 0.086f, 0.56f);
    public static readonly Vec4 DropShadow = (0.024f, 0.008f, 0.047f, 0.80f);

    public static readonly Vec4 PanelBg = (0.114f, 0.055f, 0.212f, 1.00f);
    public static readonly Vec4 PanelWell = (0.082f, 0.039f, 0.157f, 1.00f);
    public static readonly Vec4 PanelInnerLine = (0.286f, 0.157f, 0.490f, 1.00f);
    public static readonly Vec4 DividerLine = (0.310f, 0.180f, 0.510f, 1.00f);

    // Boot / Frame Gold (straight from Icon.png #FFD800 border & #FFF81E highlight, shaded with Hat Umber #735726).
    public static readonly Vec4 Gold = (1.000f, 0.847f, 0.000f, 1.00f);
    public static readonly Vec4 GoldBright = (1.000f, 0.945f, 0.520f, 1.00f);
    public static readonly Vec4 GoldFill = (0.935f, 0.765f, 0.085f, 1.00f);
    public static readonly Vec4 GoldHover = (1.000f, 0.865f, 0.220f, 1.00f);
    public static readonly Vec4 GoldPressed = (0.760f, 0.590f, 0.060f, 1.00f);
    public static readonly Vec4 GoldShade = (0.490f, 0.355f, 0.095f, 1.00f);

    // Bright Blue Jacket Cyan (from Icon.png #51AEC8 & #70DDE6).
    public static readonly Vec4 JacketCyan = (0.318f, 0.682f, 0.784f, 1.00f);
    public static readonly Vec4 JacketBright = (0.439f, 0.867f, 0.902f, 1.00f);
    public static readonly Vec4 JacketDeep = (0.115f, 0.275f, 0.380f, 1.00f);
    public static readonly Vec4 JacketFocus = (0.135f, 0.315f, 0.435f, 1.00f);
    public static readonly Vec4 JacketHover = (0.175f, 0.380f, 0.510f, 1.00f);

    // Interactive Retro Violet Surfaces.
    public static readonly Vec4 Surface = (0.165f, 0.086f, 0.302f, 1.00f);
    public static readonly Vec4 SurfaceHover = (0.235f, 0.125f, 0.415f, 1.00f);
    public static readonly Vec4 SurfacePressed = (0.120f, 0.058f, 0.225f, 1.00f);
    public static readonly Vec4 SurfaceHighlight = (0.335f, 0.195f, 0.560f, 1.00f);
    public static readonly Vec4 SurfaceShadow = (0.078f, 0.035f, 0.149f, 1.00f);
    public static readonly Vec4 SurfaceBorder = (0.445f, 0.275f, 0.710f, 1.00f);
    public static readonly Vec4 SurfaceHoverBorder = (0.640f, 0.430f, 0.940f, 1.00f);

    // Gamepad Pill (Jacket Blue) vs Keyboard Pill (Royal Violet).
    public static readonly Vec4 GamepadPillBg = (0.105f, 0.240f, 0.340f, 1.00f);
    public static readonly Vec4 GamepadPillHover = (0.155f, 0.335f, 0.460f, 1.00f);
    public static readonly Vec4 GamepadPillBorder = (0.380f, 0.740f, 0.835f, 1.00f);

    // High-contrast 10-foot typography.
    public static readonly Vec4 TextPrimary = (1.000f, 0.973f, 0.886f, 1.00f);
    public static readonly Vec4 TextSecondary = (0.810f, 0.745f, 0.925f, 1.00f);
    public static readonly Vec4 TextMuted = (0.565f, 0.490f, 0.705f, 1.00f);
    public static readonly Vec4 TextOnGold = (0.105f, 0.043f, 0.185f, 1.00f);
    public static readonly Vec4 TextOnCyan = (0.055f, 0.125f, 0.185f, 1.00f);
    public static readonly Vec4 TextGamepad = (0.720f, 0.955f, 0.980f, 1.00f);
    public static readonly Vec4 TextShadow = (0.035f, 0.012f, 0.065f, 0.92f);

    // Status & Error accents.
    public static readonly Vec4 ErrorBg = (0.345f, 0.085f, 0.135f, 0.98f);
    public static readonly Vec4 ErrorBorder = (0.945f, 0.340f, 0.390f, 1.00f);
    public static readonly Vec4 ErrorStripe = (0.975f, 0.380f, 0.425f, 1.00f);
    public static readonly Vec4 WarningStripe = (1.000f, 0.800f, 0.160f, 1.00f);
    public static readonly Vec4 OsdBg = (0.118f, 0.058f, 0.220f, 0.97f);
}
