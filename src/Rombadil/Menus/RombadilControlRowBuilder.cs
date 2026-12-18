namespace Rombadil;

/// <summary>Mounts category headers and inline-rebinding control rows inside <see cref="RombadilControlsMenu"/>.</summary>
[Root]
public class RombadilControlRowBuilder(
    RootUi ui,
    RombadilStyle s,
    RombadilDraw draw,
    RombadilControls controls)
{
    public EntMut MountCategoryHeader(EntMut content, string category, bool isFirst)
    {
        Node(content, out var header)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, isFirst ? 28f : 40f))
            .PaddingV((4f, isFirst ? 2f : 14f, 4f, 4f))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(12f);
        {
            Node(header)
                .Mutate(s.SectionHeader)
                .AlignmentV(Alignment.Vertical)
                .TextV(category.ToUpperInvariant());

            Node(header)
                .Mutate(s.Divider)
                .SizeWeightTypeV(SizeWeightType.Proportional)
                .SizeWeightV(1f)
                .AlignmentV(Alignment.Vertical);
        }

        return header;
    }

    public EntMut MountControlRow(
        EntMut content,
        RombadilScrollHandle scroll,
        Func<bool> isVisible,
        RombadilControlRebindRow row,
        List<RombadilControlBindingSlot> slots,
        out EntMut firstFocusable)
    {
        var actionId = row.ActionId;
        var step = row.CompositeStep;
        controls.CollectRowBindings(actionId, step, slots);

        bool IsCapturing(int bindingIndex) =>
            controls.IsCapturingRebind
            && controls.CapturingAction == actionId
            && controls.CapturingStep == step
            && controls.CapturingBindingIndex == bindingIndex;

        Node(content, out var line)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.ControlRowHeight))
            .PaddingV((12f, 4f, 8f, 4f))
            .ColorF(() => line.IsHoveredR ? RombadilTheme.SurfaceHover : RombadilTheme.PanelBg)
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(10f)
            .OnDrawF(() =>
            {
                if (line.IsHoveredR)
                    draw.DrawOptionRowChrome(line, false);
            });
        {
            Node(line)
                .Mutate(s.BoldBodyText)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .TextV(row.DisplayName);

            Node(line, out var bindingsRow)
                .SizeWeightTypeV(SizeWeightType.Self)
                .AlignmentV(Alignment.Vertical)
                .SizeRelativeV((0, 0))
                .SizeInnerSumRelativeV((1, 0))
                .SizeV((0, 34f))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.None)
                .InnerSpacingV(8f);
            {
                if (slots.Count == 0)
                {
                    firstFocusable = MountSlotButton(
                        bindingsRow, line, scroll, isVisible,
                        () => IsCapturing(-1),
                        false,
                        () => IsCapturing(-1) ? controls.RebindPreview : "Unbound",
                        () => controls.BeginRebind(actionId, step, -1));
                }
                else
                {
                    firstFocusable = default;

                    for (var i = 0; i < slots.Count; i++)
                    {
                        var btn = MountBoundChip(bindingsRow, line, scroll, isVisible, actionId, step, slots[i], IsCapturing);

                        if (firstFocusable == default)
                            firstFocusable = btn;
                    }

                    MountSlotButton(
                        bindingsRow, line, scroll, isVisible,
                        () => IsCapturing(-1),
                        false,
                        () => IsCapturing(-1) ? controls.RebindPreview : "+",
                        () => controls.BeginRebind(actionId, step, -1));
                }
            }
        }

        return line;
    }

    private EntMut MountBoundChip(
        EntMut bindingsRow,
        EntMut line,
        RombadilScrollHandle scroll,
        Func<bool> isVisible,
        InputActionId actionId,
        int step,
        RombadilControlBindingSlot slot,
        Func<int, bool> isCapturing)
    {
        var idx = slot.BindingIndex;
        var label = slot.Label;

        Node(bindingsRow, out var chip)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((0, 0))
            .SizeInnerSumRelativeV((1, 0))
            .SizeV((0, 34f))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.None)
            .InnerSpacingV(3f);
        {
            var mainBtn = MountSlotButton(
                chip, line, scroll, isVisible,
                () => isCapturing(idx),
                slot.IsGamepad,
                () => isCapturing(idx) ? controls.RebindPreview : label,
                () => controls.BeginRebind(actionId, step, idx));

            Node(chip, out var clearBtn)
                .Mutate(n => s.PillButton(n, NeverActive, false))
                .SizeTextRelativeV((0, 0))
                .SizeV((28f, 34f))
                .TextPaddingV((0, 0, 0, 0))
                .TextV("×")
                .OnUpdateF(() =>
                {
                    if (isVisible() && ui.Focus.IsKeyboardFocused(clearBtn))
                        scroll.EnsureFocusedVisible(line);
                })
                .OnClickF(() => controls.ClearBinding(actionId, step, idx));

            return mainBtn;
        }
    }

    private EntMut MountSlotButton(
        EntMut parent,
        EntMut line,
        RombadilScrollHandle scroll,
        Func<bool> isVisible,
        Func<bool> active,
        bool gamepadTint,
        Func<ReadOnlySpan<char>> text,
        Action onClick)
    {
        Node(parent, out var btn)
            .Mutate(n => s.PillButton(n, active, gamepadTint))
            .TextF(text)
            .OnUpdateF(() =>
            {
                if (isVisible() && ui.Focus.IsKeyboardFocused(btn))
                    scroll.EnsureFocusedVisible(line);
            })
            .OnClickF(onClick);

        return btn;
    }

    private static bool NeverActive() => false;
}
