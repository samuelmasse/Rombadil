namespace Rombadil;

/// <summary>Two-tab couch-friendly Settings screen (Audio &amp; Video | Display) with zero scrollbars and LB/RB switching.</summary>
[Root]
public class RombadilSettingsMenu(
    RootUi ui,
    RootPerf perf,
    PerfOverlayWindowState windowState,
    RombadilStyle s,
    RombadilOptionRow rows,
    RombadilDisplaySettingsMenu displayMenu,
    RombadilSettings settings,
    RombadilOsd osd)
{
    private static readonly string[] PaletteNames = ["Composite", "Smooth", "Sharp", "Grayscale"];
    private static readonly string[] RegionNames = ["Auto", "NTSC 60 Hz", "PAL 50 Hz"];
    private static readonly PerfOverlayMode[] PerfModes = [PerfOverlayMode.Off, PerfOverlayMode.Micro, PerfOverlayMode.Compact];
    private static readonly string[] PerfNames = ["Off", "Micro", "Compact"];

    public void Create(EntMut root, Func<bool> isVisible, Action onBack)
    {
        var tab = 0;
        var wasVisible = false;
        var hint = string.Empty;
        EntMut firstAudioRow = default;
        EntMut firstDisplayRow = default;
        EntMut audioTabBtn = default;
        EntMut displayTabBtn = default;

        void SetHint(string text) => hint = text;

        bool IsTabFocused() =>
            (audioTabBtn != default && audioTabBtn.IsFocusedR)
            || (displayTabBtn != default && displayTabBtn.IsFocusedR);

        void SwitchTab(int next, bool keepFocusInTabs)
        {
            if (tab == next)
                return;

            tab = next;
            hint = string.Empty;

            if (tab == 1)
                windowState.RefreshMonitors(true);

            var target = keepFocusInTabs
                ? (tab == 0 ? audioTabBtn : displayTabBtn)
                : (tab == 0 ? firstAudioRow : firstDisplayRow);

            if (isVisible() && target != default && ui.Focus.IsKeyboardNavigation)
                ui.Focus.Focus(target, true);
        }

        Node(root, out var panel)
            .SizeRelativeV((1, 1))
            .InnerLayoutV(InnerLayout.VerticalList)
            .InnerSizingV(InnerSizing.VerticalWeight)
            .InnerSpacingV(12f)
            .OnUpdateF(() =>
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
                    windowState.RefreshMonitors(true);
                    var target = tab == 0 ? firstAudioRow : firstDisplayRow;

                    if (target != default && ui.Focus.IsKeyboardNavigation)
                        ui.Focus.Focus(target, true);
                }

                if (ui.Input.PagePrev.WasPressed || ui.Input.PageNext.WasPressed)
                    SwitchTab(tab == 0 ? 1 : 0, IsTabFocused());
            });
        {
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
                    .TextV("Settings");

                Node(header)
                    .SizeWeightV(1f);

                Node(header, out var tabs)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((0, 1))
                    .SizeInnerSumRelativeV((1, 0))
                    .InnerLayoutV(InnerLayout.HorizontalList)
                    .InnerSizingV(InnerSizing.None)
                    .InnerSpacingV(8f);
                {
                    Node(tabs, out audioTabBtn)
                        .Mutate(n => s.Tab(n, () => tab == 0))
                        .TextV("Audio & Video")
                        .OnClickF(() => SwitchTab(0, true));

                    Node(tabs, out displayTabBtn)
                        .Mutate(n => s.Tab(n, () => tab == 1))
                        .TextV("Display")
                        .OnClickF(() => SwitchTab(1, true));
                }
            }

            Node(panel, out var audioPage)
                .SizeWeightV(1f)
                .SizeRelativeV((1, 0))
                .InnerLayoutV(InnerLayout.VerticalList)
                .InnerSpacingV(8f)
                .IsDisabledF(() => tab != 0);
            {
                firstAudioRow = rows.CreateVolume(
                    audioPage,
                    "Master Volume",
                    "Master audio volume. Select to mute.",
                    () => settings.MasterVolume,
                    () => settings.Muted,
                    delta => settings.AdjustVolume(delta),
                    settings.ToggleMute,
                    SetHint);

                rows.CreateChoice(
                    audioPage,
                    "Aspect Ratio",
                    "4:3 NTSC (8:7 pixel aspect) or 1:1 square pixels.",
                    () => settings.AspectMode == RombadilAspectMode.Ntsc ? "4:3 NTSC" : "1:1 Square",
                    _ => settings.AspectMode = settings.AspectMode == RombadilAspectMode.Ntsc
                        ? RombadilAspectMode.Square
                        : RombadilAspectMode.Ntsc,
                    SetHint);

                rows.CreateToggle(
                    audioPage,
                    "Overscan Crop",
                    "Crop 8px from the top and bottom edges.",
                    () => settings.OverscanCrop,
                    () => settings.OverscanCrop = !settings.OverscanCrop,
                    SetHint);

                rows.CreateToggle(
                    audioPage,
                    "Integer Scaling",
                    "Scale video to exact integer multiples.",
                    () => settings.IntegerScaling,
                    () => settings.IntegerScaling = !settings.IntegerScaling,
                    SetHint);

                rows.CreateChoice(
                    audioPage,
                    "Color Palette",
                    "NES color palette.",
                    () => PaletteNames[(int)settings.Palette],
                    delta =>
                    {
                        var next = ((int)settings.Palette + delta + PaletteNames.Length) % PaletteNames.Length;
                        settings.Palette = (NesPalettePreset)next;
                    },
                    SetHint);

                rows.CreateChoice(
                    audioPage,
                    "Region Timing",
                    "NTSC (60 Hz) or PAL (50 Hz) timing. Applies on next load.",
                    () => RegionNames[(int)settings.RegionMode],
                    delta =>
                    {
                        var next = ((int)settings.RegionMode + delta + RegionNames.Length) % RegionNames.Length;
                        settings.RegionMode = (RombadilRegionMode)next;
                        osd.ShowInfo("Region timing applies on next ROM load");
                    },
                    SetHint);

                rows.CreateChoice(
                    audioPage,
                    "Perf Overlay",
                    "Show FPS, frame timing, and mapper info.",
                    () =>
                    {
                        var idx = Array.IndexOf(PerfModes, perf.Mode);
                        return idx >= 0 ? PerfNames[idx] : "Off";
                    },
                    delta =>
                    {
                        var idx = Math.Max(0, Array.IndexOf(PerfModes, perf.Mode));
                        perf.Mode = PerfModes[(idx + delta + PerfModes.Length) % PerfModes.Length];
                    },
                    SetHint);
            }

            Node(panel, out var displayPage)
                .SizeWeightV(1f)
                .SizeRelativeV((1, 0))
                .IsDisabledF(() => tab != 1);
            {
                firstDisplayRow = displayMenu.Create(displayPage, SetHint);
            }

            Node(panel)
                .Mutate(s.Divider);

            Node(panel, out var bottomRow)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, RombadilTheme.CompactButtonHeight))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.HorizontalWeight)
                .InnerSpacingV(12f);
            {
                Node(bottomRow)
                    .Mutate(s.MetaText)
                    .SizeWeightV(1f)
                    .SizeRelativeV((0, 1))
                    .TextF(() => hint);

                Node(bottomRow)
                    .Mutate(s.CompactButton)
                    .TextV("Back")
                    .OnClickF(() =>
                    {
                        windowState.CancelEdit();
                        onBack();
                    });
            }
        }
    }
}
