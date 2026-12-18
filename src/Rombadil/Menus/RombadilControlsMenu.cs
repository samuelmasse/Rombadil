namespace Rombadil;

/// <summary>SHROOM-inspired couch-readable Controls screen with inline press-to-bind capture and LB/RB category tabs.</summary>
[Root]
public class RombadilControlsMenu(
    RootUi ui,
    RombadilStyle s,
    RombadilScrollView scrollView,
    RombadilControlRowBuilder rowBuilder,
    RombadilControls controls)
{
    private static readonly (string Filter, string Label)[] CategoryTabs =
    [
        ("", "All"),
        ("Player 1", "Player 1"),
        ("Player 2", "Player 2"),
        ("Emulator", "Emulator"),
    ];

    public void Create(EntMut root, Func<bool> isVisible, Action onBack)
    {
        var rows = new List<RombadilControlRebindRow>();
        var slots = new List<RombadilControlBindingSlot>();
        var mountedNodes = new List<EntMut>();
        var tabButtons = new EntMut[CategoryTabs.Length];
        var tabIndex = 0;
        var builtRevision = -1L;
        var builtDefCount = -1;
        var wasVisible = false;
        RombadilScrollHandle scroll = null!;
        EntMut content = default;

        Node(root, out var panel)
            .SizeRelativeV((1, 1))
            .InnerLayoutV(InnerLayout.VerticalList)
            .InnerSizingV(InnerSizing.VerticalWeight)
            .InnerSpacingV(12f);

        Node(panel, out var header)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.TabHeight))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(12f);
        {
            Node(header)
                .Mutate(s.Heading)
                .AlignmentV(Alignment.Vertical)
                .TextV("Controls");

            Node(header)
                .SizeWeightV(1f);

            Node(header, out var tabRow)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((0, 1))
                .SizeInnerSumRelativeV((1, 0))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.None)
                .InnerSpacingV(6f);
            {
                for (var i = 0; i < CategoryTabs.Length; i++)
                {
                    var idx = i;
                    Node(tabRow, out tabButtons[i])
                        .Mutate(n => s.Tab(n, () => tabIndex == idx))
                        .TextV(CategoryTabs[i].Label)
                        .OnClickF(() => SelectCategory(idx, true));
                }
            }
        }

        scroll = scrollView.Create(
            panel,
            RombadilTheme.ControlRowHeight,
            () => isVisible() && !controls.IsCapturingRebind,
            out _,
            out content);

        Node(panel)
            .Mutate(s.Divider);

        Node(panel, out var bottomRow)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.CompactButtonHeight))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(10f);
        {
            Node(bottomRow)
                .Mutate(s.BoldBodyText)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .TextColorV(RombadilTheme.Gold)
                .TextF(() => controls.IsCapturingRebind ? "Press a key or button  ·  Esc to cancel" : string.Empty);

            Node(bottomRow)
                .Mutate(s.CompactButton)
                .TextV("Reset Defaults")
                .OnClickF(controls.ResetDefaults);

            Node(bottomRow)
                .Mutate(s.CompactButton)
                .TextV("Back")
                .OnClickF(() =>
                {
                    controls.CancelRebind();
                    onBack();
                });
        }

        panel.Mutate().OnUpdateF(() =>
        {
            var visible = isVisible();

            if (!visible)
            {
                wasVisible = false;
                return;
            }

            if (!wasVisible)
            {
                wasVisible = true;
                RebuildRows(true, true);
            }

            if (!controls.IsCapturingRebind)
            {
                if (ui.Input.PagePrev.WasPressed)
                    SelectCategory((tabIndex + CategoryTabs.Length - 1) % CategoryTabs.Length, IsTabFocused());
                else if (ui.Input.PageNext.WasPressed)
                    SelectCategory((tabIndex + 1) % CategoryTabs.Length, IsTabFocused());
            }

            if (builtRevision != controls.Revision || builtDefCount != controls.DefinitionCount)
                RebuildRows(false, false);
        });

        RebuildRows(true, false);

        bool IsTabFocused()
        {
            for (var i = 0; i < tabButtons.Length; i++)
            {
                if (tabButtons[i] != default && tabButtons[i].IsFocusedR)
                    return true;
            }

            return false;
        }

        void SelectCategory(int next, bool keepFocusInTabs)
        {
            if (tabIndex == next)
                return;

            controls.CancelRebind();
            tabIndex = next;
            RebuildRows(true, !keepFocusInTabs);

            if (keepFocusInTabs && isVisible() && tabButtons[next] != default && ui.Focus.IsKeyboardNavigation)
                ui.Focus.Focus(tabButtons[next], true);
        }

        void RebuildRows(bool resetScroll, bool focusFirstControl)
        {
            for (var i = 0; i < mountedNodes.Count; i++)
                NodesRemove(content, mountedNodes[i]);

            mountedNodes.Clear();
            controls.CollectRebindRows(rows);
            builtRevision = controls.Revision;
            builtDefCount = controls.DefinitionCount;

            if (resetScroll)
                scroll.Reset();

            var filter = CategoryTabs[tabIndex].Filter;
            var showHeaders = filter.Length == 0;
            var lastCategory = string.Empty;
            var firstButton = default(EntMut);

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];

                if (!showHeaders && !row.Category.Equals(filter, StringComparison.Ordinal))
                    continue;

                if (showHeaders && !row.Category.Equals(lastCategory, StringComparison.Ordinal))
                {
                    var isFirst = lastCategory.Length == 0;
                    lastCategory = row.Category;
                    mountedNodes.Add(rowBuilder.MountCategoryHeader(content, lastCategory, isFirst));
                }

                var line = rowBuilder.MountControlRow(content, scroll, isVisible, row, slots, out var primaryBtn);
                mountedNodes.Add(line);

                if (firstButton == default)
                    firstButton = primaryBtn;

                if (row.ActionId == controls.Bridge.Id)
                    mountedNodes.Add(rowBuilder.MountCategoryHeader(content, "HOLD BRIDGE FOR CONTROLLER SHORTCUTS", false));
            }

            if (focusFirstControl && isVisible() && firstButton != default && ui.Focus.IsKeyboardNavigation)
                ui.Focus.Focus(firstButton, true);

            if (!resetScroll)
                scroll.Clamp();
        }
    }
}
