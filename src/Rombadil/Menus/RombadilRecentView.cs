namespace Rombadil;

/// <summary>Scrollable Recent Games view embedded inside the Home screen Recent tab.</summary>
[Root]
public class RombadilRecentView(
    RootUi ui,
    RombadilStyle s,
    RombadilDraw draw,
    RombadilScrollView scrollView,
    RombadilSettings settings,
    RombadilSession session,
    RombadilOsd osd)
{
    public Action Create(EntMut root, Func<bool> isVisible, EntMut fallbackFocus, out Func<string> statusText)
    {
        var lastCount = -1;
        var lastFirst = string.Empty;
        var pendingFocus = false;
        var status = "RECENT GAMES";
        EntMut firstRow = default;
        EntMut content = default;
        RombadilScrollHandle scroll = null!;

        Node(root, out var container)
            .SizeRelativeV((1, 1))
            .InnerLayoutV(InnerLayout.VerticalList)
            .InnerSizingV(InnerSizing.VerticalWeight);

        scroll = scrollView.Create(container, 56f, isVisible, out _, out content);
        content.Mutate().InnerSpacingV(6f);

        container.Mutate()
            .OnRefreshF(Sync)
            .OnUpdateF(Sync);

        statusText = () => status;
        return () => pendingFocus = true;

        void Sync()
        {
            Rebuild();

            if (isVisible() && pendingFocus && ui.Focus.IsKeyboardNavigation)
            {
                pendingFocus = false;
                var target = firstRow != default ? firstRow : fallbackFocus;

                if (target != default)
                    ui.Focus.Focus(target, true);
            }
        }

        void Rebuild()
        {
            var recents = settings.RecentRoms;
            string first = recents.Count > 0 ? recents[0] : string.Empty;

            if (lastCount == recents.Count && lastFirst == first)
                return;

            lastCount = recents.Count;
            lastFirst = first;
            status = recents.Count == 0
                ? "RECENT GAMES"
                : recents.Count == 1 ? "RECENT  ·  1 GAME" : $"RECENT  ·  {recents.Count} GAMES";
            firstRow = default;
            NodesClear(content);
            scroll.Reset();

            if (recents.Count == 0)
            {
                Node(content)
                    .Mutate(s.MetaText)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((1, 0))
                    .SizeV((0, 72f))
                    .FontSizeV(RombadilTheme.BodyTextSize)
                    .TextAlignmentV(Alignment.Center)
                    .TextV("No recent games.");
                return;
            }

            for (int i = 0; i < recents.Count; i++)
            {
                string path = recents[i];
                string fileName = Path.GetFileNameWithoutExtension(path);
                bool exists = File.Exists(path);

                Node(content, out var row)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((1, 0))
                    .SizeV((0, 52f))
                    .PaddingV((30f, 0, 10f, 0))
                    .InnerLayoutV(InnerLayout.HorizontalList)
                    .InnerSizingV(InnerSizing.HorizontalWeight)
                    .InnerSpacingV(10f)
                    .IsSelectableV(true)
                    .IsFocusableV(true)
                    .CursorF(() => CursorShape.Hand)
                    .ColorF(() => RombadilDraw.RowFill(row, row.IsFocusedR))
                    .OnDrawF(() => draw.DrawOptionRowChrome(row, row.IsFocusedR))
                    .OnClickF(() =>
                    {
                        if (exists)
                            session.TryLaunchRomPath(path);
                        else osd.SetErrorBanner($"ROM file not found: {path}");
                    })
                    .OnUpdateF(() =>
                    {
                        if (isVisible() && ui.Focus.IsKeyboardFocused(row))
                            scroll.EnsureFocusedVisible(row);
                    });
                {
                    if (firstRow == default)
                        firstRow = row;

                    Node(row)
                        .Mutate(s.BoldBodyText)
                        .SizeWeightV(1f)
                        .SizeRelativeV((0, 1))
                        .FontSizeV(RombadilTheme.ButtonTextSize)
                        .TextColorV(exists ? RombadilTheme.TextPrimary : RombadilTheme.TextMuted)
                        .TextV(exists ? fileName : $"{fileName}  (missing)");

                    Node(row, out var removeBtn)
                        .Mutate(s.CompactButton)
                        .AlignmentV(Alignment.Vertical)
                        .SizeTextRelativeV((0, 0))
                        .SizeV((34f, 34f))
                        .TextPaddingV((0, 0, 0, 0))
                        .TextV("×")
                        .OnUpdateF(() =>
                        {
                            if (isVisible() && ui.Focus.IsKeyboardFocused(removeBtn))
                                scroll.EnsureFocusedVisible(row);
                        })
                        .OnClickF(() =>
                        {
                            settings.RemoveRecentRom(path);
                            lastCount = -1;
                            container.RefreshCountFV = 1;
                        });
                }
            }

            if (recents.Count > 1)
            {
                Node(content, out var clearRow)
                    .Mutate(s.CompactButton)
                    .AlignmentV(Alignment.Right)
                    .MarginV((0, 6f, 0, 0))
                    .TextV("Clear Recent")
                    .OnUpdateF(() =>
                    {
                        if (isVisible() && ui.Focus.IsKeyboardFocused(clearRow))
                            scroll.EnsureFocusedVisible(clearRow);
                    })
                    .OnClickF(() =>
                    {
                        settings.ClearRecentRoms();
                        lastCount = -1;
                        container.RefreshCountFV = 1;
                    });
            }
        }
    }
}
