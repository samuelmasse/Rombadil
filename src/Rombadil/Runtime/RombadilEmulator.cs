namespace Rombadil;

[Rombadil]
public class RombadilEmulator
{
    private readonly NesEmulator nes;
    private NesPalettePreset appliedPalette;

    public NesRomHeader Header => nes.Header;
    public NesRegion Region => nes.Region;
    public double CpuHz => nes.CpuHz;
    public long CyclesPerFrame => nes.CyclesPerFrame;
    public int BatterySaveSize => nes.BatterySaveSize;
    public bool BatterySaveDirty => nes.BatterySaveDirty;

    public RombadilEmulator(RombadilRom rom, RombadilFramebuffer framebuffer, RombadilAudio audio, RombadilSettings settings)
    {
        var region = settings.ResolveRegion(rom.Header);
        nes = new(rom.Bytes, framebuffer.Pixels, audio.Samples, region);
        appliedPalette = settings.Palette;
        nes.SetPalette(appliedPalette);
    }

    public void SyncPalette(NesPalettePreset preset)
    {
        if (appliedPalette == preset)
            return;

        appliedPalette = preset;
        nes.SetPalette(preset);
    }

    public void Reset() => nes.Reset();

    public long Step(long cycles) => nes.Step(cycles);

    public void SetButtons1(NesButtons buttons) => nes.SetButtons1(buttons);

    public void SetButtons2(NesButtons buttons) => nes.SetButtons2(buttons);

    public void LoadBatterySave(ReadOnlySpan<byte> source) => nes.LoadBatterySave(source);

    public void CopyBatterySave(Span<byte> destination) => nes.CopyBatterySave(destination);

    public void MarkBatterySaveClean() => nes.MarkBatterySaveClean();

    public byte[] SaveState() => nes.SaveState();

    public bool TryLoadState(ReadOnlySpan<byte> data, [NotNullWhen(false)] out string? error) =>
        nes.TryLoadState(data, out error);
}
