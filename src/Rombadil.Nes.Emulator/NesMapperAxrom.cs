namespace Rombadil;

public class NesMapperAxrom : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly int prgMask;
    private readonly int chrMask;
    private byte selectedBank;
    private int selectedBankBase;

    public NesMapperAxrom(
        Memory<byte> prg,
        Memory<byte> chr,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        prgMask = ComputePow2Mask(prg.Length);
        chrMask = ComputePow2Mask(chr.Length);
        mirroring = NesMirroring.SingleScreenLow;
    }

    public override void Write(ushort addr, byte value)
    {
        selectedBank = (byte)(value & 0x07);
        selectedBankBase = WrapIndex(selectedBank * 0x8000, prg.Length, prgMask);
        mirroring = (value & 0x10) != 0 ? NesMirroring.SingleScreenHigh : NesMirroring.SingleScreenLow;
    }

    public override byte Read(ushort addr) => prg.Span[selectedBankBase + (addr - 0x8000)];

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        return chr.Span[WrapIndex(addr, chr.Length, chrMask)];
    }

    protected override void SaveMapperState(BinaryWriter writer) => writer.Write(selectedBank);

    protected override void LoadMapperState(BinaryReader reader)
    {
        selectedBank = reader.ReadByte();
        selectedBankBase = WrapIndex(selectedBank * 0x8000, prg.Length, prgMask);
    }
}
