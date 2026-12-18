namespace Rombadil;

public class NesMapperCamerica : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly bool allowSingleScreen;
    private byte selectedBank;

    public NesMapperCamerica(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        bool allowSingleScreen,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
        this.allowSingleScreen = allowSingleScreen;
    }

    public override byte Read(ushort addr)
    {
        if (addr < 0x8000)
            return 0;

        if (addr < 0xC000)
            return prg.Span[(selectedBank * 0x4000 + (addr - 0x8000)) % prg.Length];

        return prg.Span[prg.Length - 0x4000 + (addr - 0xC000)];
    }

    public override void Write(ushort addr, byte value)
    {
        if (addr >= 0x9000 && addr <= 0x9FFF && allowSingleScreen)
        {
            mirroring = (value & 0b0001_0000) != 0 ? NesMirroring.SingleScreenHigh : NesMirroring.SingleScreenLow;
            return;
        }

        if (addr >= 0xC000)
            selectedBank = (byte)(value & 0x0F);
    }

    public override byte ReadChr(ushort addr) => chr.Length == 0 ? ReadChrRam(addr) : chr.Span[addr % chr.Length];

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    protected override void SaveMapperState(BinaryWriter writer) => writer.Write(selectedBank);

    protected override void LoadMapperState(BinaryReader reader) => selectedBank = reader.ReadByte();
}
