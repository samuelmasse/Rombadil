namespace Rombadil;

/// <summary>Hold-LT control bridge overlay that pauses gameplay and displays live emulator shortcuts.</summary>
[Root]
public class RombadilBridgeMenu(
    RootUi ui,
    RootScreen screen,
    RootPerf perf,
    RombadilStyle s,
    RombadilDraw draw,
    RombadilSettings settings,
    RombadilSession session,
    RombadilPromptHelper prompts)
{
    public void Create(EntMut root)
    {
        Vec2 CardSize()
        {
            var area = ui.Default.Size;
            float w = area.X > 0f ? Math.Clamp(MathF.Round(area.X - 64f), 640f, 740f) : 720f;
            return (w, 382f);
        }

        Node(root, out var backdrop)
            .SizeRelativeV((1, 1))
            .ColorV(RombadilTheme.BridgeScrim)
            .IsDisabledF(() => !session.IsBridgeActive || session.IsPaused);
        {
            Node(backdrop, out var card)
                .Mutate(s.Panel)
                .SizeRelativeV((0, 0))
                .SizeF(CardSize);
            {
                Node(card, out var header)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((1, 0))
                    .SizeV((0, 32f))
                    .InnerLayoutV(InnerLayout.HorizontalList)
                    .InnerSizingV(InnerSizing.HorizontalWeight)
                    .InnerSpacingV(12f);
                {
                    Node(header)
                        .Mutate(s.Heading)
                        .AlignmentV(Alignment.Vertical)
                        .TextV("Emulator Controls");

                    Node(header)
                        .SizeWeightV(1f);

                    MountBadge(header, () => $"HOLD {prompts.BridgeTriggerLabel()}", true);
                }

                Node(card)
                    .Mutate(s.Divider);

                Node(card, out var columns)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .InnerLayoutV(InnerLayout.HorizontalList)
                    .InnerSizingV(InnerSizing.HorizontalWeight)
                    .InnerSpacingV(20f);
                {
                    Node(columns, out var leftCol)
                        .SizeWeightV(1f)
                        .SizeRelativeV((0, 1))
                        .InnerLayoutV(InnerLayout.VerticalList)
                        .InnerSpacingV(8f);
                    {
                        MountRow(
                            leftCol,
                            () => prompts.BridgeActionKey("Emulator", "QuickSave", "RB"),
                            "Quick Save",
                            () => $"Slot {settings.ActiveSaveSlot}",
                            () => false);

                        MountRow(
                            leftCol,
                            () => prompts.BridgeActionKey("Emulator", "QuickLoad", "LB"),
                            "Quick Load",
                            () => $"Slot {settings.ActiveSaveSlot}",
                            () => false);

                        MountRow(
                            leftCol,
                            () => prompts.BridgeActionKey("Emulator", "FastForward", "RT"),
                            "Fast-Forward",
                            () => session.FastForward ? "On" : "Off",
                            () => session.FastForward);

                        MountRow(
                            leftCol,
                            () => prompts.BridgeAxisKey("Emulator", "Speed", "LS Left / LS Right"),
                            "Speed",
                            () => $"{session.EmulationSpeed:0.##}x",
                            () => Math.Abs(session.EmulationSpeed - 1.0) > 0.01);

                        MountRow(
                            leftCol,
                            () => prompts.BridgeActionKey("Emulator", "Pause", "Start"),
                            "Pause Menu",
                            () => string.Empty,
                            () => false);
                    }

                    Node(columns, out var rightCol)
                        .SizeWeightV(1f)
                        .SizeRelativeV((0, 1))
                        .InnerLayoutV(InnerLayout.VerticalList)
                        .InnerSpacingV(8f);
                    {
                        MountRow(
                            rightCol,
                            () => prompts.BridgeAxisKey("Emulator", "Volume", "LS Down / LS Up"),
                            "Volume",
                            () => settings.Muted ? "Muted" : $"{settings.MasterVolume}%",
                            () => settings.Muted);

                        MountRow(
                            rightCol,
                            () => prompts.BridgeActionKey("Emulator", "Mute", "RS"),
                            "Mute Audio",
                            () => settings.Muted ? "On" : "Off",
                            () => settings.Muted);

                        MountRow(
                            rightCol,
                            () => prompts.BridgeActionKey("Engine", "ToggleFullscreen", "Y"),
                            "Fullscreen",
                            () => screen.IsFullscreen ? "On" : "Off",
                            () => screen.IsFullscreen);

                        MountRow(
                            rightCol,
                            () => prompts.BridgeActionKey("Engine", "PerfOverlay", "LS"),
                            "Perf Overlay",
                            FormatPerfMode,
                            () => perf.Mode != PerfOverlayMode.Off);
                    }
                }

                Node(card)
                    .Mutate(s.Divider);

                Node(card)
                    .Mutate(s.LegendBar)
                    .TextF(() => $"Release {prompts.BridgeTriggerLabel()} to resume");
            }
        }
    }

    private void MountRow(
        EntMut parent,
        Func<string> keyText,
        string label,
        Func<string> statusText,
        Func<bool> highlight)
    {
        Node(parent, out var row)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((1, 0))
            .SizeV((0, 34f))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingV(10f);
        {
            MountBadge(row, keyText, false);

            Node(row)
                .Mutate(s.BoldBodyText)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .FontSizeV(RombadilTheme.PillTextSize)
                .TextV(label);

            Node(row)
                .Mutate(s.MetaText)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((0, 1))
                .SizeTextRelativeV((1, 0))
                .TextColorF(() => highlight() ? RombadilTheme.Gold : RombadilTheme.TextSecondary)
                .TextF(() => statusText());
        }
    }

    private void MountBadge(EntMut parent, Func<string> text, bool goldAccent)
    {
        Node(parent, out var pill)
            .Mutate(s.BoldBodyText)
            .SizeWeightTypeV(SizeWeightType.Self)
            .AlignmentV(Alignment.Vertical)
            .SizeRelativeV((0, 0))
            .SizeTextRelativeV((1, 0))
            .SizeV((0, 28f))
            .FontSizeV(RombadilTheme.MetaTextSize)
            .TextPaddingV((10f, 0, 10f, 0))
            .TextAlignmentV(Alignment.Center)
            .ColorV(goldAccent ? RombadilTheme.GoldFill : RombadilTheme.GamepadPillBg)
            .TextColorV(goldAccent ? RombadilTheme.TextOnGold : RombadilTheme.TextGamepad)
            .OnDrawF(() => draw.DrawButtonChrome(pill, goldAccent, false, false, !goldAccent))
            .TextF(() => text());
    }

    private string FormatPerfMode() => perf.Mode switch
    {
        PerfOverlayMode.Micro => "Micro",
        PerfOverlayMode.Compact => "Compact",
        _ => "Off",
    };
}
