namespace Rombadil;

/// <summary>Provides active ROM, mapper, region, and emulation speed diagnostics to AlvorKit's performance overlay.</summary>
[Root]
public class RombadilPerfSection(RombadilSettings settings) : IPerfSection
{
    private string romName = string.Empty;
    private int mapperNumber = -1;
    private NesRegion region = NesRegion.Ntsc;
    private double speed = 1.0;
    private bool paused;
    private bool fastForward;

    public void SetHome()
    {
        romName = string.Empty;
        mapperNumber = -1;
        paused = false;
        fastForward = false;
        speed = 1.0;
    }

    public void SetRunning(RombadilRom rom, NesRegion activeRegion)
    {
        romName = rom.DisplayName;
        mapperNumber = rom.Header.MapperNumber;
        region = activeRegion;
    }

    public void UpdateStatus(double currentSpeed, bool isPaused, bool isFastForward)
    {
        speed = currentSpeed;
        paused = isPaused;
        fastForward = isFastForward;
    }

    public void WriteRows(PerfRowBuffer buffer)
    {
        if (romName.Length == 0)
        {
            buffer.AddRow("NES: Home", "Rombadil\nNo ROM loaded.");
            return;
        }

        string shortTitle = romName.Length > 38 ? romName[..35] + "..." : romName;
        buffer.AddRow($"ROM: {shortTitle}", $"Active Cartridge\n{romName}");

        string mapperName = NesMapperCatalog.GetName(mapperNumber);
        string regionTag = region == NesRegion.Pal ? "PAL 50Hz" : "NTSC 60Hz";
        buffer.AddRow($"Map: #{mapperNumber} {mapperName} ({regionTag})",
            $"Cartridge Mapper & Timing\nMapper {mapperNumber} ({mapperName}) running at {regionTag}.");

        string runState = paused ? "Paused" : fastForward ? "Fast-Forward" : $"{speed:0.00}x";
        string audioState = settings.Muted ? "Muted" : $"Vol {settings.MasterVolume}%";
        buffer.AddRow($"Run: {runState}  |  Audio: {audioState}",
            "Emulation Speed & Audio\nCurrent emulation rate and master audio volume.");
    }
}
