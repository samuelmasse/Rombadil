namespace Rombadil;

public class NesMapperUxrom : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly int prgMask;
    private readonly int chrMask;
    private readonly int lastBankBase;
    private readonly bool busConflicts;
    private byte selectedBank;
    private int selectedBankBase;

    public NesMapperUxrom(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        bool busConflicts,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
        this.busConflicts = busConflicts;
        prgMask = ComputePow2Mask(prg.Length);
        chrMask = ComputePow2Mask(chr.Length);
        lastBankBase = prg.Length - 0x4000;
    }

    public override void Write(ushort addr, byte value)
    {
        if (addr < 0x8000)
            return;

        if (busConflicts)
            value &= Read(addr);

        selectedBank = (byte)(value & 0x0F);
        selectedBankBase = WrapIndex(selectedBank * 0x4000, prg.Length, prgMask);
    }

    public override byte Read(ushort addr)
    {
        if (addr < 0x8000)
            return 0;

        if (addr < 0xC000)
            return prg.Span[selectedBankBase + (addr - 0x8000)];

        return prg.Span[lastBankBase + (addr - 0xC000)];
    }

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
        selectedBankBase = WrapIndex(selectedBank * 0x4000, prg.Length, prgMask);
    }
}
