namespace Rombadil;

/// <summary>Couch-friendly single-column option rows driven by D-Pad Left/Right, A/Enter, or mouse click.</summary>
[Root]
public class RombadilOptionRow(RootUi ui, RombadilStyle s, RombadilDraw draw)
{
    public EntMut CreateChoice(
        EntMut parent,
        string label,
        string description,
        Func<string> valueText,
        Action<int> step,
        Action<string> setHint)
    {
        Node(parent, out var row)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.OptionRowHeight))
            .PaddingV((30f, 0, 14f, 0))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(10f)
            .IsSelectableV(true)
            .IsFocusableV(true)
            .CursorF(() => CursorShape.Hand)
            .ColorF(() => RombadilDraw.RowFill(row, row.IsFocusedR))
            .OnDrawF(() => draw.DrawOptionRowChrome(row, row.IsFocusedR))
            .OnClickF(() => step(1))
            .OnUpdateF(() =>
            {
                if (row.IsFocusedR || row.IsHoveredR)
                    setHint(description);

                if (row.IsFocusedR)
                {
                    var dx = ui.Input.Navigate.DigitalStep.X;

                    if (dx != 0)
                        step(dx);
                }
            });
        {
            Node(row)
                .Mutate(s.BoldBodyText)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .TextV(label);

            MountStepArrow(row, "◄", () => step(-1));

            Node(row)
                .Mutate(s.BoldBodyText)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((0, 1))
                .SizeV((268f, 0))
                .TextAlignmentV(Alignment.Center)
                .TextColorF(() => row.IsFocusedR ? RombadilTheme.TextPrimary : RombadilTheme.TextSecondary)
                .TextF(() => valueText());

            MountStepArrow(row, "►", () => step(1));
        }

        return row;
    }

    public EntMut CreateToggle(
        EntMut parent,
        string label,
        string description,
        Func<bool> get,
        Action toggle,
        Action<string> setHint)
    {
        Node(parent, out var row)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.OptionRowHeight))
            .PaddingV((30f, 0, 18f, 0))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(10f)
            .IsSelectableV(true)
            .IsFocusableV(true)
            .CursorF(() => CursorShape.Hand)
            .ColorF(() => RombadilDraw.RowFill(row, row.IsFocusedR))
            .OnDrawF(() => draw.DrawOptionRowChrome(row, row.IsFocusedR))
            .OnClickF(toggle)
            .OnUpdateF(() =>
            {
                if (row.IsFocusedR || row.IsHoveredR)
                    setHint(description);

                if (row.IsFocusedR && ui.Input.Navigate.DigitalStep.X != 0)
                    toggle();
            });
        {
            Node(row)
                .Mutate(s.BoldBodyText)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .TextV(label);

            Node(row, out var badge)
                .Mutate(s.BoldBodyText)
                .SizeWeightTypeV(SizeWeightType.Self)
                .AlignmentV(Alignment.Vertical)
                .SizeRelativeV((0, 0))
                .SizeV((76f, 30f))
                .FontSizeV(RombadilTheme.PillTextSize)
                .TextAlignmentV(Alignment.Center)
                .ColorF(() => RombadilDraw.ButtonFill(badge, get(), false, false, false))
                .TextColorF(() => get() ? RombadilTheme.TextOnGold : RombadilTheme.TextSecondary)
                .TextF(() => get() ? "ON" : "OFF")
                .OnDrawF(() => draw.DrawButtonChrome(badge, get(), false, false, false));
        }

        return row;
    }

    public EntMut CreateVolume(
        EntMut parent,
        string label,
        string description,
        Func<int> getVolume,
        Func<bool> isMuted,
        Action<int> step,
        Action toggleMute,
        Action<string> setHint)
    {
        Node(parent, out var row)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.OptionRowHeight))
            .PaddingV((30f, 0, 14f, 0))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(10f)
            .IsSelectableV(true)
            .IsFocusableV(true)
            .CursorF(() => CursorShape.Hand)
            .ColorF(() => RombadilDraw.RowFill(row, row.IsFocusedR))
            .OnDrawF(() => draw.DrawOptionRowChrome(row, row.IsFocusedR))
            .OnClickF(toggleMute)
            .OnUpdateF(() =>
            {
                if (row.IsFocusedR || row.IsHoveredR)
                    setHint(description);

                if (row.IsFocusedR)
                {
                    var dx = ui.Input.Navigate.DigitalStep.X;

                    if (dx != 0)
                        step(dx * 5);
                }
            });
        {
            Node(row)
                .Mutate(s.BoldBodyText)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .TextV(label);

            MountStepArrow(row, "◄", () => step(-5));

            Node(row, out var bar)
                .SizeWeightTypeV(SizeWeightType.Self)
                .AlignmentV(Alignment.Vertical)
                .SizeRelativeV((0, 0))
                .SizeV((176f, 22f))
                .OnDrawF(() => draw.DrawVolumeBar(bar, getVolume() / 100f, isMuted()));

            Node(row)
                .Mutate(s.BoldBodyText)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((0, 1))
                .SizeV((68f, 0))
                .TextAlignmentV(Alignment.Center)
                .TextColorF(() => isMuted() ? RombadilTheme.TextMuted : RombadilTheme.TextPrimary)
                .TextF(() => isMuted() ? "Muted" : $"{getVolume()}%");

            MountStepArrow(row, "►", () => step(5));
        }

        return row;
    }

    public EntMut CreateAction(
        EntMut parent,
        string label,
        string description,
        string actionText,
        Action onActivate,
        Action<string> setHint)
    {
        Node(parent, out var row)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.OptionRowHeight))
            .PaddingV((30f, 0, 18f, 0))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(10f)
            .IsSelectableV(true)
            .IsFocusableV(true)
            .CursorF(() => CursorShape.Hand)
            .ColorF(() => RombadilDraw.RowFill(row, row.IsFocusedR))
            .OnDrawF(() => draw.DrawOptionRowChrome(row, row.IsFocusedR))
            .OnClickF(onActivate)
            .OnUpdateF(() =>
            {
                if (row.IsFocusedR || row.IsHoveredR)
                    setHint(description);
            });
        {
            Node(row)
                .Mutate(s.BoldBodyText)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .TextV(label);

            Node(row)
                .Mutate(s.MetaText)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((0, 1))
                .SizeTextRelativeV((1, 0))
                .TextColorF(() => row.IsFocusedR ? RombadilTheme.Gold : RombadilTheme.TextSecondary)
                .TextV(actionText);
        }

        return row;
    }

    private void MountStepArrow(EntMut row, string glyph, Action onClick)
    {
        Node(row, out var arrow)
            .Mutate(s.BoldBodyText)
            .SizeWeightTypeV(SizeWeightType.Self)
            .AlignmentV(Alignment.Vertical)
            .SizeRelativeV((0, 0))
            .SizeV((34f, 34f))
            .FontSizeV(RombadilTheme.PillTextSize)
            .TextAlignmentV(Alignment.Center)
            .TextColorF(() => arrow.IsHoveredR ? RombadilTheme.Gold : RombadilTheme.JacketBright)
            .TextV(glyph)
            .IsSelectableV(true)
            .CursorF(() => CursorShape.Hand)
            .OnClickF(onClick);
    }
}
