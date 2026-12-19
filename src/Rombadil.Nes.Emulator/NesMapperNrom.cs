namespace Rombadil;

public class NesMapperNrom : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly int prgMask;

    public NesMapperNrom(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
        prgMask = ComputePow2Mask(prg.Length);
    }

    public override byte Read(ushort addr) => prg.Span[WrapIndex(addr - 0x8000, prg.Length, prgMask)];

    public override byte ReadChr(ushort addr) => chr.Length == 0 ? ReadChrRam(addr) : chr.Span[addr];
    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }
}
