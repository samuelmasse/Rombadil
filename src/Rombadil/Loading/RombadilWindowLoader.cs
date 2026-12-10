namespace Rombadil;

[RombadilLoader]
public class RombadilWindowLoader(RootScreen screen)
{
    private const float NtscPixelAspect = 8f / 7f;

    public void Run()
    {
        Thread.CurrentThread.Priority = ThreadPriority.Highest;

        float correctedPixelWidth = NesPpu.ScreenWidth * NtscPixelAspect;
        var monitorSize = screen.MonitorSize;
        float scale = MathF.Min(
            monitorSize.X * 4 / 5 / correctedPixelWidth,
            monitorSize.Y * 4 / 5 / (float)NesPpu.ScreenHeight);

        screen.Size = ((uint)Math.Round(correctedPixelWidth * scale), (uint)Math.Round(NesPpu.ScreenHeight * scale));
        screen.IsVisible = true;
    }
}
