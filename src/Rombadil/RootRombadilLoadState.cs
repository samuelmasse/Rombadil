namespace Rombadil;

[Root]
public class RootRombadilLoadState(
    RootScreen screen,
    RombadilAppOptions options,
    RombadilControls controls,
    RombadilSession session) : State
{
    private const float NtscPixelAspect = 8f / 7f;

    public override void Load()
    {
        ConfigureWindow();
        controls.EnsureRegistered();
        session.Initialize();

        if (!string.IsNullOrWhiteSpace(options.InitialRomPath) && session.TryLaunchRomPath(options.InitialRomPath))
            return;

        session.ReturnHome();
    }

    private void ConfigureWindow()
    {
        if (options.ApplyDefaultWindowSize)
        {
            float correctedPixelWidth = NesPpu.ScreenWidth * NtscPixelAspect;
            var monitorSize = screen.MonitorSize;
            float scale = MathF.Min(
                monitorSize.X * 4 / 5 / correctedPixelWidth,
                monitorSize.Y * 4 / 5 / (float)NesPpu.ScreenHeight);
            uint width = Math.Max(920u, (uint)Math.Round(correctedPixelWidth * scale));
            uint height = Math.Max(660u, (uint)Math.Round(NesPpu.ScreenHeight * scale));
            screen.Size = (width, height);
        }

        screen.IsVisible = true;
    }
}
