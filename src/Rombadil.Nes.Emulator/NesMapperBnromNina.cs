namespace Rombadil;

public class NesMapperBnromNina : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly bool isNina;
    private byte prgBank;
    private byte chrBank0;
    private byte chrBank1;

    public NesMapperBnromNina(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        bool isNina,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
        this.isNina = isNina;
    }

    public override byte Read(ushort addr) => prg.Span[(prgBank * 0x8000 + (addr - 0x8000)) % prg.Length];

    public override void Write(ushort addr, byte value)
    {
        if (!isNina && addr >= 0x8000)
            prgBank = value;
    }

    public override void WritePrgRam(ushort addr, byte value)
    {
        base.WritePrgRam(addr, value);

        if (!isNina)
            return;

        switch (addr)
        {
            case 0x7FFD: prgBank = (byte)(value & 0b0000_0001); break;
            case 0x7FFE: chrBank0 = (byte)(value & 0b0000_1111); break;
            case 0x7FFF: chrBank1 = (byte)(value & 0b0000_1111); break;
        }
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        if (!isNina)
            return chr.Span[addr % chr.Length];

        int bank = addr < 0x1000 ? chrBank0 : chrBank1;
        return chr.Span[(bank * 0x1000 + (addr & 0x0FFF)) % chr.Length];
    }

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    protected override void SaveMapperState(BinaryWriter writer)
    {
        writer.Write(prgBank);
        writer.Write(chrBank0);
        writer.Write(chrBank1);
    }

    protected override void LoadMapperState(BinaryReader reader)
    {
        prgBank = reader.ReadByte();
        chrBank0 = reader.ReadByte();
        chrBank1 = reader.ReadByte();
    }
}
