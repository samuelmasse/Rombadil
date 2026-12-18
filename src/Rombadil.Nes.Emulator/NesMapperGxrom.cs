namespace Rombadil;

public class NesMapperGxrom : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private byte prgBank;
    private byte chrBank;

    public NesMapperGxrom(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
    }

    public override byte Read(ushort addr) => prg.Span[(prgBank * 0x8000 + (addr - 0x8000)) % prg.Length];

    public override void Write(ushort addr, byte value)
    {
        if (addr < 0x8000)
            return;

        prgBank = (byte)((value >> 4) & 0b0000_0011);
        chrBank = (byte)(value & 0b0000_0011);
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        return chr.Span[(chrBank * 0x2000 + addr) % chr.Length];
    }

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    protected override void SaveMapperState(BinaryWriter writer)
    {
        writer.Write(prgBank);
        writer.Write(chrBank);
    }

    protected override void LoadMapperState(BinaryReader reader)
    {
        prgBank = reader.ReadByte();
        chrBank = reader.ReadByte();
    }
}
