namespace Rombadil;

public class NesMapperMmc1 : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly bool prgRamAlwaysEnabled;
    private byte shift = 0x10;
    private byte control = 0x0C;
    private byte chrBank0;
    private byte chrBank1;
    private byte prgBank;
    private bool suppressSerialWrites;
    private Mmc1BankCache banks;

    public override bool NeedsCpuCycleStep => suppressSerialWrites;

    public NesMapperMmc1(
        Memory<byte> prg,
        Memory<byte> chr,
        NesCartridgeRamSizes ram) : this(prg, chr, ram, false) { }

    public NesMapperMmc1(
        Memory<byte> prg,
        Memory<byte> chr,
        NesCartridgeRamSizes ram,
        bool prgRamAlwaysEnabled) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.prgRamAlwaysEnabled = prgRamAlwaysEnabled;
        banks.PrgMask = ComputePow2Mask(prg.Length);
        banks.ChrMask = ComputePow2Mask(chr.Length);
        UpdateMirroring();
        UpdateBankCache();
    }

    public override void Write(ushort addr, byte value)
    {
        if (addr >= 0x6000 && addr <= 0x7FFF)
        {
            WritePrgRam(addr, value);
            return;
        }

        if (addr < 0x8000)
            return;

        WritePrgRom(addr, value);
    }

    public override void WritePrgRom(ushort addr, byte value)
    {
        if (suppressSerialWrites)
            return;

        suppressSerialWrites = true;

        if ((value & 0x80) != 0)
        {
            shift = 0x10;
            control |= 0x0C;
            UpdateMirroring();
            UpdateBankCache();
            return;
        }

        bool complete = (shift & 1) != 0;
        shift = (byte)((shift >> 1) | ((value & 1) << 4));

        if (complete)
        {
            int reg = (addr >> 13) & 0b11;

            switch (reg)
            {
                case 0: control = shift; UpdateMirroring(); break;
                case 1: chrBank0 = shift; break;
                case 2: chrBank1 = shift; break;
                case 3: prgBank = shift; break;
            }

            shift = 0x10;
            UpdateBankCache();
        }
    }

    public override byte Read(ushort addr)
    {
        if (addr >= 0x6000 && addr <= 0x7FFF)
            return ReadPrgRam(addr);

        if (addr < 0x8000)
            return 0;

        return ReadPrgRom(addr);
    }

    public override byte ReadPrgRom(ushort addr) =>
        prg.Span[(addr < 0xC000 ? banks.PrgBase0 : banks.PrgBase1) + (addr & 0x3FFF)];

    public override void WritePrgRam(ushort addr, byte value)
    {
        if (!PrgRamDisabled)
            WritePrgRamOffset(addr - 0x6000, value);
    }

    public override byte ReadPrgRam(ushort addr)
    {
        if (PrgRamDisabled)
            return 0;

        return ReadPrgRamOffset(addr - 0x6000);
    }

    public override void StepCpuCycle() => suppressSerialWrites = false;

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        return chr.Span[(addr < 0x1000 ? banks.ChrBase0 : banks.ChrBase1) + (addr & 0x0FFF)];
    }

    private void UpdateMirroring()
    {
        mirroring = (control & 0b11) switch
        {
            0 => NesMirroring.SingleScreenLow,
            1 => NesMirroring.SingleScreenHigh,
            2 => NesMirroring.Vertical,
            _ => NesMirroring.Horizontal,
        };
    }

    private bool PrgRamDisabled => !prgRamAlwaysEnabled && (prgBank & 0x10) != 0;

    private int PrgBaseOffset
    {
        get
        {
            if (prg.Length <= 0x40000)
                return 0;

            return ((chrBank0 >> 4) & 1) * 0x40000;
        }
    }

    protected override void SaveMapperState(BinaryWriter writer)
    {
        writer.Write(shift);
        writer.Write(control);
        writer.Write(chrBank0);
        writer.Write(chrBank1);
        writer.Write(prgBank);
        writer.Write(suppressSerialWrites);
    }

    protected override void LoadMapperState(BinaryReader reader)
    {
        shift = reader.ReadByte();
        control = reader.ReadByte();
        chrBank0 = reader.ReadByte();
        chrBank1 = reader.ReadByte();
        prgBank = reader.ReadByte();
        suppressSerialWrites = reader.ReadBoolean();
        UpdateBankCache();
    }

    private void UpdateBankCache()
    {
        int mode = (control >> 2) & 0b11;
        int prgSelect = prgBank & 0x0F;
        int prgBase = PrgBaseOffset;

        if (mode is 0 or 1)
        {
            int bank = (prgSelect & 0x0E) * 0x4000;
            banks.PrgBase0 = WrapIndex(prgBase + bank, prg.Length, banks.PrgMask);
            banks.PrgBase1 = WrapIndex(prgBase + bank + 0x4000, prg.Length, banks.PrgMask);
        }
        else if (mode == 2)
        {
            banks.PrgBase0 = WrapIndex(prgBase, prg.Length, banks.PrgMask);
            banks.PrgBase1 = WrapIndex(prgBase + prgSelect * 0x4000, prg.Length, banks.PrgMask);
        }
        else
        {
            banks.PrgBase0 = WrapIndex(prgBase + prgSelect * 0x4000, prg.Length, banks.PrgMask);
            banks.PrgBase1 = WrapIndex(prgBase + 0x40000 - 0x4000, prg.Length, banks.PrgMask);
        }

        if (chr.Length == 0)
            return;

        if ((control & 0x10) != 0)
        {
            banks.ChrBase0 = WrapIndex(chrBank0 * 0x1000, chr.Length, banks.ChrMask);
            banks.ChrBase1 = WrapIndex(chrBank1 * 0x1000, chr.Length, banks.ChrMask);
        }
        else
        {
            int bank = (chrBank0 & 0xFE) * 0x1000;
            banks.ChrBase0 = WrapIndex(bank, chr.Length, banks.ChrMask);
            banks.ChrBase1 = WrapIndex(bank + 0x1000, chr.Length, banks.ChrMask);
        }
    }

    private struct Mmc1BankCache
    {
        public int PrgMask;
        public int ChrMask;
        public int PrgBase0;
        public int PrgBase1;
        public int ChrBase0;
        public int ChrBase1;
    }
}
