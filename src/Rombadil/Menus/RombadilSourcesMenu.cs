namespace Rombadil;

/// <summary>Unified Sources view: manage added ROM folders, browse disk folders with a controller, or use Pick Folder.</summary>
[Root]
public class RombadilSourcesMenu(
    RootUi ui,
    RombadilStyle s,
    RombadilDraw draw,
    RombadilScrollView scrollView,
    RombadilSettings settings,
    RombadilLibraryNavState nav,
    RombadilSession session)
{
    public Action Create(EntMut root, Func<bool> isVisible, Action onBack, Action onAdded)
    {
        var entries = new List<RombadilLibraryEntry>();
        var mounted = new List<EntMut>();
        var builtLibRev = -1;
        var builtNavRev = -1;
        var currentRomCount = 0;
        RombadilScrollHandle scroll = null!;
        EntMut content = default;
        EntMut addThisBtn = default;
        EntMut pickFolderBtn = default;

        Node(root, out var panel)
            .SizeRelativeV((1, 1))
            .InnerLayoutV(InnerLayout.VerticalList)
            .InnerSizingV(InnerSizing.VerticalWeight)
            .InnerSpacingV(12f);

        void RequestRefresh() => panel.RefreshCountFV = 1;

        Node(panel, out var header)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, RombadilTheme.ButtonHeight))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(8f);
        {
            Node(header)
                .Mutate(s.Heading)
                .AlignmentV(Alignment.Vertical)
                .TextV("Sources");

            Node(header)
                .SizeWeightV(1f);

            Node(header, out addThisBtn)
                .Mutate(s.PrimaryButton)
                .SizeV((0, RombadilTheme.CompactButtonHeight))
                .TextPaddingV((16f, 0, 16f, 0))
                .AlignmentV(Alignment.Vertical)
                .IsDisabledF(() => nav.PickerPath == null)
                .TextV("Add This Folder")
                .OnClickF(() =>
                {
                    if (nav.PickerPath == null) return;
                    session.AddLibraryFolder(nav.PickerPath);
                    onAdded();
                });

            Node(header, out pickFolderBtn)
                .Mutate(s.CompactButton)
                .TextPaddingV((14f, 0, 14f, 0))
                .AlignmentV(Alignment.Vertical)
                .TextV(RombadilLibraryFs.OpenFileManagerLabel())
                .OnClickF(() => { if (session.TryPickLibraryFolder()) onAdded(); });

            Node(header)
                .Mutate(s.CompactButton)
                .TextPaddingV((14f, 0, 14f, 0))
                .AlignmentV(Alignment.Vertical)
                .TextV("Back")
                .OnClickF(() => { if (nav.TryStepPickerUp()) RequestRefresh(); else onBack(); });
        }

        Node(panel, out var pathRow)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, 24f))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(12f)
            .IsDisabledF(() => nav.PickerPath == null);
        {
            Node(pathRow)
                .Mutate(s.SectionHeader)
                .SizeWeightTypeV(SizeWeightType.Proportional)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .SizeTextRelativeV((0, 0))
                .SizeV((0, 0))
                .TextF(() => nav.PickerPath ?? string.Empty);

            Node(pathRow)
                .Mutate(s.MetaText)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((0, 1))
                .SizeTextRelativeV((1, 0))
                .SizeV((0, 0))
                .TextF(() => currentRomCount > 0 ? RombadilLibraryFs.FormatRomCount(currentRomCount) : "0 ROMs");
        }

        Node(panel)
            .Mutate(s.Divider);

        scroll = scrollView.Create(panel, 54f, isVisible, out _, out content);
        content.Mutate().InnerSpacingV(6f);

        panel.Mutate()
            .OnRefreshF(() => Rebuild())
            .OnUpdateF(() =>
            {
                if (builtLibRev != settings.LibraryRevision || builtNavRev != nav.PickerRevision)
                    Rebuild();
            });

        return RequestRefresh;

        void Rebuild()
        {
            for (var i = 0; i < mounted.Count; i++)
                NodesRemove(content, mounted[i]);

            mounted.Clear();
            scroll.Reset();
            builtLibRev = settings.LibraryRevision;
            builtNavRev = nav.PickerRevision;

            var firstFocusable = nav.PickerPath == null ? BuildRootView() : BuildSubfolderView(nav.PickerPath);

            if (isVisible() && ui.Focus.IsKeyboardNavigation)
            {
                var target = firstFocusable != default
                    ? firstFocusable
                    : (nav.PickerPath != null ? addThisBtn : pickFolderBtn);

                if (target != default)
                    ui.Focus.Focus(target, true);
            }
        }

        EntMut BuildRootView()
        {
            currentRomCount = 0;
            EntMut first = default;
            var folders = settings.LibraryFolders;

            if (folders.Count > 0)
            {
                MountSectionLabel("ADDED FOLDERS", false);

                for (var i = 0; i < folders.Count; i++)
                {
                    var row = MountAddedFolderRow(folders[i]);
                    mounted.Add(row);

                    if (first == default)
                        first = row;
                }
            }

            MountSectionLabel("ADD FOLDER", folders.Count > 0);
            RombadilLibraryFs.CollectQuickLocations(entries);
            var browseFirst = MountBrowseEntries();

            if (browseFirst != default && (first == default || nav.PickerPath == null && folders.Count == 0))
                first = browseFirst;

            return first;
        }

        EntMut BuildSubfolderView(string currentPath)
        {
            currentRomCount = RombadilLibraryFs.CountDirectRoms(currentPath);
            RombadilLibraryFs.ListDirectory(currentPath, false, entries);

            var upRow = MountEntryRow(
                "↑  Parent Folder", "UP", RombadilTheme.Gold, () => { if (nav.TryStepPickerUp()) RequestRefresh(); });
            mounted.Add(upRow);
            var browseFirst = MountBrowseEntries();

            if (entries.Count == 0)
            {
                Node(content, out var note)
                    .Mutate(s.MetaText)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((1, 0))
                    .SizeV((0, 48f))
                    .TextAlignmentV(Alignment.Center)
                    .TextV(currentRomCount > 0
                        ? $"{RombadilLibraryFs.FormatRomCount(currentRomCount)} in this folder."
                        : "No subfolders.");
                mounted.Add(note);
            }

            if (currentRomCount > 0)
                return addThisBtn;

            return browseFirst != default ? browseFirst : upRow;
        }

        EntMut MountBrowseEntries()
        {
            EntMut first = default;
            var exited = nav.TakeLastExitedPickerPath();
            EntMut matchedExited = default;

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var badgeColor = entry.Badge.EndsWith("ROMs", StringComparison.Ordinal) || entry.Badge == "1 ROM"
                    ? RombadilTheme.Gold
                    : RombadilTheme.JacketBright;
                var row = MountEntryRow(
                    entry.Name, entry.Badge, badgeColor, () => { nav.OpenPickerFolder(entry.FullPath); RequestRefresh(); });
                mounted.Add(row);

                if (exited != null && string.Equals(entry.FullPath, exited, StringComparison.OrdinalIgnoreCase))
                    matchedExited = row;

                if (first == default)
                    first = row;
            }

            return matchedExited != default ? matchedExited : first;
        }

        void MountSectionLabel(string text, bool topGap)
        {
            Node(content, out var headerRow)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, 22f))
                .MarginV((0, topGap ? 8f : 0f, 0, 0))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.HorizontalWeight)
                .InnerSpacingV(10f);
            {
                Node(headerRow)
                    .Mutate(s.SectionHeader)
                    .AlignmentV(Alignment.Vertical)
                    .TextV(text);

                Node(headerRow)
                    .Mutate(s.Divider)
                    .SizeWeightTypeV(SizeWeightType.Proportional)
                    .SizeWeightV(1f)
                    .AlignmentV(Alignment.Vertical);
            }

            mounted.Add(headerRow);
        }

        EntMut MountAddedFolderRow(string folder)
        {
            var name = RombadilLibraryFs.GetFolderDisplayName(folder);
            var exists = Directory.Exists(folder);
            var roms = exists ? RombadilLibraryFs.CountDirectRoms(folder) : 0;
            var meta = exists ? RombadilLibraryFs.FormatRomCount(roms) : "Missing";
            var row = CreateRow(52f, 10f, () => { nav.OpenLibrarySource(folder); onAdded(); });
            {
                Node(row)
                    .Mutate(s.BoldBodyText)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((0, 1))
                    .SizeTextRelativeV((1, 0))
                    .TextColorV(exists ? RombadilTheme.TextPrimary : RombadilTheme.TextMuted)
                    .TextV(name);

                Node(row)
                    .Mutate(s.MetaText)
                    .SizeWeightV(1f)
                    .SizeRelativeV((0, 1))
                    .TextColorF(() => row.IsFocusedR ? RombadilTheme.TextSecondary : RombadilTheme.TextMuted)
                    .TextV(folder);

                Node(row)
                    .Mutate(s.MetaText)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((0, 1))
                    .SizeTextRelativeV((1, 0))
                    .TextColorV(exists ? RombadilTheme.JacketBright : RombadilTheme.ErrorStripe)
                    .TextV(meta);

                Node(row, out var removeBtn)
                    .Mutate(s.CompactButton)
                    .AlignmentV(Alignment.Vertical)
                    .SizeTextRelativeV((0, 0))
                    .SizeV((34f, 34f))
                    .TextPaddingV((0, 0, 0, 0))
                    .TextV("×")
                    .OnUpdateF(() => { if (isVisible() && ui.Focus.IsKeyboardFocused(removeBtn)) scroll.EnsureFocusedVisible(row); })
                    .OnClickF(() => { settings.RemoveLibraryFolder(folder); nav.EnsureValidLibraryPath(); RequestRefresh(); });
            }

            return row;
        }

        EntMut MountEntryRow(string label, string badge, Vec4 badgeColor, Action onClick)
        {
            var row = CreateRow(48f, 16f, onClick);
            {
                Node(row)
                    .Mutate(s.BoldBodyText)
                    .SizeWeightV(1f)
                    .SizeRelativeV((0, 1))
                    .TextV(label);

                if (badge.Length > 0)
                {
                    Node(row)
                        .Mutate(s.SectionHeader)
                        .SizeRelativeV((0, 1))
                        .SizeV((0, 0))
                        .TextColorV(badgeColor)
                        .TextV(badge);
                }
            }

            return row;
        }

        EntMut CreateRow(float height, float padRight, Action onClick)
        {
            Node(content, out var row)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, height))
                .PaddingV((30f, 0, padRight, 0))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.HorizontalWeight)
                .InnerSpacingV(12f)
                .IsSelectableV(true)
                .IsFocusableV(true)
                .CursorF(() => CursorShape.Hand)
                .ColorF(() => RombadilDraw.RowFill(row, row.IsFocusedR))
                .OnDrawF(() => draw.DrawOptionRowChrome(row, row.IsFocusedR))
                .OnClickF(onClick)
                .OnUpdateF(() => { if (isVisible() && ui.Focus.IsKeyboardFocused(row)) scroll.EnsureFocusedVisible(row); });
            return row;
        }
    }
}
