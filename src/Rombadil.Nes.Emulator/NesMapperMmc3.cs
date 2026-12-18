namespace Rombadil;

public class NesMapperMmc3 : NesMapper
{
    private const long A12LowFilterCycles = 12;

    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly bool fourScreen;
    private readonly bool isMmc6;
    private readonly byte[] bankRegs = new byte[8];
    private Mmc3State s;

    public NesMapperMmc3(
        Memory<byte> prg,
        Memory<byte> chr,
        bool fourScreen,
        NesCartridgeRamSizes ram) : this(prg, chr, fourScreen, false, ram) { }

    public NesMapperMmc3(
        Memory<byte> prg,
        Memory<byte> chr,
        bool fourScreen,
        bool isMmc6,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.fourScreen = fourScreen;
        this.isMmc6 = isMmc6;
        s = new()
        {
            RamEnable = !isMmc6,
            RamWritable = !isMmc6,
            LastA12HighCycle = -100,
        };
        UpdateMirroring();
    }

    public override void Write(ushort addr, byte value)
    {
        if (addr >= 0x6000 && addr <= 0x7FFF)
        {
            WritePrgRam(addr, value);
            return;
        }

        if (addr >= 0x8000 && addr <= 0x9FFF)
        {
            WriteBankSelectOrData(addr, value);
            return;
        }

        if (addr >= 0xA000 && addr <= 0xBFFF)
        {
            WriteMirrorOrRamProtect(addr, value);
            return;
        }

        if (addr >= 0xC000 && addr <= 0xDFFF)
        {
            WriteIrqLatchOrReload(addr, value);
            return;
        }

        if (addr >= 0xE000)
            WriteIrqEnable(addr);
    }

    public override byte Read(ushort addr)
    {
        if (addr >= 0x6000 && addr <= 0x7FFF)
            return ReadPrgRam(addr);

        if (addr < 0x8000)
            return 0;

        int bank = (addr - 0x8000) / 0x2000;
        int offset = addr & 0x1FFF;
        int bankCount = prg.Length / 0x2000;

        int mappedBank = bank switch
        {
            0 => s.PrgMode ? bankCount - 2 : bankRegs[6],
            1 => bankRegs[7],
            2 => s.PrgMode ? bankRegs[6] : bankCount - 2,
            _ => bankCount - 1,
        };

        int mappedAddr = (mappedBank * 0x2000 + offset) % prg.Length;
        return prg.Span[mappedAddr];
    }

    public override void WritePrgRam(ushort addr, byte value)
    {
        if (isMmc6)
        {
            WriteMmc6Ram(addr, value);
            return;
        }

        if (s.RamEnable && s.RamWritable)
            WritePrgRamOffset(addr - 0x6000, value);
    }

    public override byte ReadPrgRam(ushort addr)
    {
        if (isMmc6)
            return ReadMmc6Ram(addr);

        return s.RamEnable ? ReadPrgRamOffset(addr - 0x6000) : (byte)0;
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        (int bank, int offset) = ResolveChrSlot(addr);
        int regValue = bank < 2 ? bankRegs[bank] & 0xFE : bankRegs[bank];
        return chr.Span[(regValue * 0x400 + offset) % chr.Length];
    }

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    public override void NotifyPpuAddress(ushort addr, long ppuCycle)
    {
        bool a12High = (addr & 0x1000) != 0;

        if (a12High)
        {
            if (!s.LastA12High && ppuCycle - s.LastA12HighCycle >= A12LowFilterCycles)
                ClockIrq();

            s.LastA12HighCycle = ppuCycle;
        }

        s.LastA12High = a12High;
    }

    private void WriteBankSelectOrData(ushort addr, byte value)
    {
        if ((addr & 1) == 0)
        {
            s.BankSelect = value;
            s.PrgMode = (value & 0b0100_0000) != 0;
            s.ChrMode = (value & 0b1000_0000) != 0;

            if (isMmc6)
            {
                s.Mmc6RamMasterEnable = (value & 0b0010_0000) != 0;

                if (!s.Mmc6RamMasterEnable)
                    s.Mmc6RamProtect = 0;
            }
        }
        else
        {
            int bank = s.BankSelect & 0b0000_0111;
            bankRegs[bank] = bank >= 6 ? (byte)(value & 0x3F) : value;
        }
    }

    private void WriteMirrorOrRamProtect(ushort addr, byte value)
    {
        if ((addr & 1) == 0)
        {
            s.Mirror = (byte)(value & 1);
            UpdateMirroring();
        }
        else if (isMmc6)
        {
            if (s.Mmc6RamMasterEnable)
                s.Mmc6RamProtect = value;
        }
        else
        {
            s.RamEnable = (value & 0b1000_0000) != 0;
            s.RamWritable = (value & 0b0100_0000) == 0;
        }
    }

    private void WriteIrqLatchOrReload(ushort addr, byte value)
    {
        if ((addr & 1) == 0)
            s.IrqLatch = value;
        else
        {
            s.IrqCounter = 0;
            s.IrqReload = true;
        }
    }

    private void WriteIrqEnable(ushort addr)
    {
        if ((addr & 1) == 0)
        {
            s.IrqEnable = false;
            irqPending = false;
        }
        else s.IrqEnable = true;
    }

    private byte ReadMmc6Ram(ushort addr)
    {
        if (!s.Mmc6RamMasterEnable || addr < 0x7000)
            return 0;

        int offset = addr & 0x03FF;
        bool highHalf = offset >= 0x200;
        bool readable = highHalf ? (s.Mmc6RamProtect & 0b1000_0000) != 0 : (s.Mmc6RamProtect & 0b0010_0000) != 0;
        return readable ? ReadPrgRamOffset(offset) : (byte)0;
    }

    private void WriteMmc6Ram(ushort addr, byte value)
    {
        if (!s.Mmc6RamMasterEnable || addr < 0x7000)
            return;

        int offset = addr & 0x03FF;
        bool highHalf = offset >= 0x200;
        byte mask = highHalf ? (byte)0b1100_0000 : (byte)0b0011_0000;

        if ((s.Mmc6RamProtect & mask) == mask)
            WritePrgRamOffset(offset, value);
    }

    private (int Bank, int Offset) ResolveChrSlot(ushort addr)
    {
        if (s.ChrMode)
        {
            if (addr < 0x0800) return (2 + addr / 0x0400, addr & 0x03FF);
            if (addr < 0x1000) return (4 + (addr - 0x0800) / 0x0400, addr & 0x03FF);
            if (addr < 0x1800) return (0, addr - 0x1000);
            return (1, addr - 0x1800);
        }

        if (addr < 0x0800) return (0, addr);
        if (addr < 0x1000) return (1, addr - 0x0800);
        if (addr < 0x1400) return (2, addr - 0x1000);
        if (addr < 0x1800) return (3, addr - 0x1400);
        if (addr < 0x1C00) return (4, addr - 0x1800);
        return (5, addr - 0x1C00);
    }

    private void UpdateMirroring()
    {
        if (fourScreen)
        {
            mirroring = NesMirroring.FourScreen;
            return;
        }

        mirroring = s.Mirror == 0 ? NesMirroring.Vertical : NesMirroring.Horizontal;
    }

    private void ClockIrq()
    {
        if (s.IrqCounter == 0 || s.IrqReload)
        {
            s.IrqCounter = s.IrqLatch;
            s.IrqReload = false;
        }
        else s.IrqCounter--;

        if (s.IrqCounter == 0 && s.IrqEnable)
            irqPending = true;
    }

    protected override void SaveMapperState(BinaryWriter writer)
    {
        writer.Write(bankRegs);
        writer.Write(s.BankSelect);
        writer.Write(s.PrgMode);
        writer.Write(s.ChrMode);
        writer.Write(s.Mirror);
        writer.Write(s.RamEnable);
        writer.Write(s.RamWritable);
        writer.Write(s.Mmc6RamMasterEnable);
        writer.Write(s.Mmc6RamProtect);
        writer.Write(s.IrqLatch);
        writer.Write(s.IrqCounter);
        writer.Write(s.IrqReload);
        writer.Write(s.IrqEnable);
        writer.Write(s.LastA12HighCycle);
        writer.Write(s.LastA12High);
    }

    protected override void LoadMapperState(BinaryReader reader)
    {
        reader.ReadExactly(bankRegs);
        s.BankSelect = reader.ReadByte();
        s.PrgMode = reader.ReadBoolean();
        s.ChrMode = reader.ReadBoolean();
        s.Mirror = reader.ReadByte();
        s.RamEnable = reader.ReadBoolean();
        s.RamWritable = reader.ReadBoolean();
        s.Mmc6RamMasterEnable = reader.ReadBoolean();
        s.Mmc6RamProtect = reader.ReadByte();
        s.IrqLatch = reader.ReadByte();
        s.IrqCounter = reader.ReadByte();
        s.IrqReload = reader.ReadBoolean();
        s.IrqEnable = reader.ReadBoolean();
        s.LastA12HighCycle = reader.ReadInt64();
        s.LastA12High = reader.ReadBoolean();
    }

    private struct Mmc3State
    {
        public byte BankSelect;
        public bool PrgMode;
        public bool ChrMode;
        public byte Mirror;
        public bool RamEnable;
        public bool RamWritable;
        public bool Mmc6RamMasterEnable;
        public byte Mmc6RamProtect;
        public byte IrqLatch;
        public byte IrqCounter;
        public bool IrqReload;
        public bool IrqEnable;
        public long LastA12HighCycle;
        public bool LastA12High;
    }
}
