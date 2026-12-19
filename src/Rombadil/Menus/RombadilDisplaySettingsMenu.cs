namespace Rombadil;

/// <summary>Couch-friendly Display settings tab backed by <see cref="PerfOverlayWindowState"/>.</summary>
[Root]
public class RombadilDisplaySettingsMenu(
    RootScreen screen,
    PerfOverlayWindowState windowState,
    RombadilOptionRow rows)
{
    private static readonly int[] ForegroundFpsStops = [0, 60, 120, 144, 240, 360];
    private static readonly int[] BackgroundFpsStops = [0, 15, 30, 60];

    public EntMut Create(EntMut root, Action<string> setHint)
    {
        Node(root, out var list)
            .SizeRelativeV((1, 1))
            .InnerLayoutV(InnerLayout.VerticalList)
            .InnerSpacingV(8f);
        {
            var first = rows.CreateChoice(
                list,
                "Window Mode",
                "Windowed, maximized, or borderless fullscreen.",
                FormatWindowMode,
                StepWindowMode,
                setHint);

            rows.CreateChoice(
                list,
                "Display Monitor",
                "Target monitor.",
                () => windowState.FormatMonitorDetailedLabel().ToString(),
                _ => windowState.CycleMonitor(),
                setHint);

            rows.CreateToggle(
                list,
                "VSync",
                "Sync frames to the monitor refresh rate.",
                () => screen.VSyncMode == VSyncMode.On,
                () => windowState.SetVSync(screen.VSyncMode == VSyncMode.On ? VSyncMode.Off : VSyncMode.On),
                setHint);

            rows.CreateChoice(
                list,
                "Max FPS",
                "Foreground frame rate cap.",
                FormatForegroundFps,
                StepForegroundFps,
                setHint);

            rows.CreateChoice(
                list,
                "Background FPS",
                "Frame rate cap while unfocused.",
                FormatBackgroundFps,
                StepBackgroundFps,
                setHint);

            rows.CreateAction(
                list,
                "Reset Display Defaults",
                "Reset display settings to defaults.",
                "Reset",
                windowState.ApplyDefaults,
                setHint);

            return first;
        }
    }

    private string FormatWindowMode() => screen.IsFullscreen
        ? "Borderless"
        : screen.WindowState == WindowState.Maximized ? "Maximized" : "Windowed";

    private void StepWindowMode(int delta)
    {
        var current = screen.IsFullscreen ? 2 : (screen.WindowState == WindowState.Maximized ? 1 : 0);
        var next = (current + delta + 3) % 3;

        if (next == 0) windowState.SetWindowed();
        else if (next == 1) windowState.SetMaximized();
        else windowState.SetBorderless();
    }

    private string FormatForegroundFps() => screen.MaxFps <= 0 ? "Uncapped" : $"{screen.MaxFps} FPS";

    private void StepForegroundFps(int delta)
    {
        var idx = ForegroundFpsStops.AsSpan().IndexOf(screen.MaxFps);
        var next = idx < 0
            ? (delta > 0 ? 1 : 0)
            : (idx + delta + ForegroundFpsStops.Length) % ForegroundFpsStops.Length;
        windowState.SetMaxFps(ForegroundFpsStops[next]);
    }

    private string FormatBackgroundFps() => screen.BackgroundMaxFps <= 0 ? "Match" : $"{screen.BackgroundMaxFps} FPS";

    private void StepBackgroundFps(int delta)
    {
        var idx = BackgroundFpsStops.AsSpan().IndexOf(screen.BackgroundMaxFps);
        var next = idx < 0
            ? (delta > 0 ? 1 : 0)
            : (idx + delta + BackgroundFpsStops.Length) % BackgroundFpsStops.Length;
        windowState.SetBackgroundMaxFps(BackgroundFpsStops[next]);
    }
}
