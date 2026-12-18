namespace Rombadil;

/// <summary>Retro Tom Bombadil UI style recipes backed by <see cref="RombadilDraw"/> and <see cref="RombadilTheme"/>.</summary>
[Root]
public class RombadilStyle(RootBlendUi bl, RombadilDraw draw)
{
    public void FullBackdrop(EntMut node) => node.Mutate()
        .SizeRelativeV((1, 1))
        .ColorV(RombadilTheme.VoidBg)
        .InnerLayoutV(InnerLayout.Board)
        .InnerAlignmentSnapV(1f)
        .IsSelectableV(true)
        .IsSilentFocusableV(true);

    public void PauseBackdrop(EntMut node) => node.Mutate()
        .SizeRelativeV((1, 1))
        .ColorV(RombadilTheme.PauseScrim)
        .InnerLayoutV(InnerLayout.Board)
        .InnerAlignmentSnapV(1f)
        .IsSelectableV(true)
        .IsSilentFocusableV(true);

    public void Panel(EntMut node) => node.Mutate()
        .AlignmentV(Alignment.Center)
        .AlignmentSnapV(1f)
        .InnerAlignmentSnapV(1f)
        .InnerLayoutV(InnerLayout.VerticalList)
        .InnerSizingV(InnerSizing.VerticalWeight)
        .InnerSpacingV(12f)
        .PaddingV((30f, 28f, 30f, 24f))
        .ColorV(RombadilTheme.PanelBg)
        .IsSelectableV(true)
        .IsSilentFocusableV(true)
        .OnDrawF(() => draw.DrawPanelChrome(node));

    public void Title(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 34f))
        .FontSizeV(RombadilTheme.TitleSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(RombadilTheme.Gold)
        .TextShadowOffsetV((2, 2))
        .TextShadowColorV(RombadilTheme.TextShadow);

    public void Heading(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 32f))
        .FontSizeV(RombadilTheme.HeadingSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(RombadilTheme.Gold)
        .TextShadowOffsetV((2, 2))
        .TextShadowColorV(RombadilTheme.TextShadow);

    public void SectionHeader(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 22f))
        .FontSizeV(RombadilTheme.SectionTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(RombadilTheme.JacketBright);

    public void BodyText(EntMut node) => node.Mutate()
        .Mutate(bl.S.Text)
        .FontSizeV(RombadilTheme.BodyTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(RombadilTheme.TextPrimary);

    public void BoldBodyText(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .FontSizeV(RombadilTheme.BodyTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(RombadilTheme.TextPrimary)
        .TextShadowOffsetV((1, 1))
        .TextShadowColorV(RombadilTheme.TextShadow);

    public void MetaText(EntMut node) => node.Mutate()
        .Mutate(bl.S.Text)
        .FontSizeV(RombadilTheme.MetaTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(RombadilTheme.TextSecondary);

    public void Divider(EntMut node) => node.Mutate()
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((1, 0))
        .SizeV((0, 2f))
        .OnDrawF(() => draw.DrawDivider(node));

    public void PrimaryButton(EntMut node) => ConfigureButton(node, true, NeverActive, false, RombadilTheme.ButtonHeight, 30f);

    public void Button(EntMut node) => ConfigureButton(node, false, NeverActive, false, RombadilTheme.ButtonHeight, 26f);

    public void CompactButton(EntMut node) => ConfigureButton(node, false, NeverActive, false, RombadilTheme.CompactButtonHeight, 20f);

    public void PillButton(EntMut node, Func<bool> active, bool gamepadTint) =>
        ConfigureButton(node, false, active, gamepadTint, 34f, 12f);

    public void FullWidthButton(EntMut node, bool primary)
    {
        ConfigureButton(node, primary, NeverActive, false, RombadilTheme.ButtonHeight, 24f);
        node.Mutate()
            .SizeRelativeV((1, 0))
            .SizeTextRelativeV((0, 0));
    }

    public void Tab(EntMut node, Func<bool> active) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, RombadilTheme.TabHeight))
        .FontSizeV(RombadilTheme.PillTextSize)
        .TextPaddingV((16f, 0, 16f, 0))
        .TextAlignmentV(Alignment.Center)
        .ColorF(() => active() ? RombadilTheme.JacketFocus
            : (node.IsHoveredR || node.IsFocusedR ? RombadilTheme.SurfaceHover : RombadilTheme.PanelWell))
        .TextColorF(() => active() ? RombadilTheme.Gold
            : (node.IsFocusedR || node.IsHoveredR ? RombadilTheme.TextPrimary : RombadilTheme.TextSecondary))
        .TextShadowOffsetV((1, 1))
        .TextShadowColorV(RombadilTheme.TextShadow)
        .IsSelectableV(true)
        .IsFocusableV(true)
        .CursorF(() => CursorShape.Hand)
        .OnDrawF(() => draw.DrawTabChrome(node, active(), node.IsFocusedR));

    public void LegendBar(EntMut node) => node.Mutate()
        .Mutate(bl.S.Text)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((1, 0))
        .SizeV((0, 24f))
        .FontSizeV(RombadilTheme.MetaTextSize)
        .TextAlignmentV(Alignment.Center)
        .TextColorV(RombadilTheme.TextMuted);

    public void ErrorBanner(EntMut node) => node.Mutate()
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((1, 0))
        .SizeV((0, 46f))
        .PaddingV((18f, 6f, 10f, 6f))
        .ColorV(RombadilTheme.ErrorBg)
        .InnerLayoutV(InnerLayout.HorizontalList)
        .InnerSizingV(InnerSizing.HorizontalWeight)
        .InnerSpacingV(12f)
        .OnDrawF(() => draw.DrawErrorChrome(node));

    public void OsdPill(EntMut node, RombadilOsd osd) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .IsFloatingV(true)
        .AlignmentV(Alignment.Top | Alignment.Horizontal)
        .OffsetV((0, 8f))
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 44f))
        .FontSizeV(RombadilTheme.BodyTextSize)
        .TextAlignmentV(Alignment.Center)
        .TextPaddingV((22f, 0, 18f, 0))
        .ColorF(() => osd.ToastKind == RombadilOsdKind.Error ? RombadilTheme.ErrorBg : RombadilTheme.OsdBg)
        .TextColorV(RombadilTheme.TextPrimary)
        .TextShadowOffsetV((1, 1))
        .TextShadowColorV(RombadilTheme.TextShadow)
        .OnDrawF(() => draw.DrawOsdChrome(node, osd.ToastKind));

    private void ConfigureButton(EntMut node, bool primary, Func<bool> active, bool gamepadTint, float height, float padX)
    {
        node.Mutate()
            .Mutate(bl.S.EmphasisText)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((0, 0))
            .SizeTextRelativeV((1, 0))
            .SizeV((0, height))
            .FontSizeV(height >= RombadilTheme.ButtonHeight ? RombadilTheme.ButtonTextSize : RombadilTheme.PillTextSize)
            .TextPaddingV((padX, 0, padX, 0))
            .TextAlignmentV(Alignment.Center)
            .ColorF(() => RombadilDraw.ButtonFill(node, primary, active(), node.IsFocusedR, gamepadTint))
            .TextColorF(() => primary ? RombadilTheme.TextOnGold
                : gamepadTint ? RombadilTheme.TextGamepad
                    : (active() ? RombadilTheme.Gold
                        : (node.IsFocusedR || node.IsHoveredR ? RombadilTheme.TextPrimary : RombadilTheme.TextSecondary)))
            .IsSelectableV(true)
            .IsFocusableV(true)
            .CursorF(() => CursorShape.Hand)
            .OnDrawF(() => draw.DrawButtonChrome(node, primary, active(), node.IsFocusedR, gamepadTint));

        if (!primary)
        {
            node.Mutate()
                .TextShadowOffsetV((1, 1))
                .TextShadowColorV(RombadilTheme.TextShadow);
        }
    }

    private static bool NeverActive() => false;
}
