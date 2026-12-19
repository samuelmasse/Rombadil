namespace Rombadil;

public class NesMapperVrc6 : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly bool swapAddressLines;
    private readonly byte[] chrBanks = new byte[8];
    private readonly NesVrc6Audio audio = new();
    private Vrc6State s;

    public NesMapperVrc6(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        bool swapAddressLines,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
        this.swapAddressLines = swapAddressLines;
    }

    public override byte Read(ushort addr)
    {
        if (addr >= 0x6000 && addr <= 0x7FFF)
            return ReadPrgRam(addr);

        if (addr >= 0x8000)
            return ReadPrgRom(addr);

        return 0;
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

        int reg = DecodeRegister(addr);

        switch (addr & 0xF000)
        {
            case 0x8000: s.PrgBank16 = (byte)(value & 0x0F); break;
            case 0x9000 or 0xA000: audio.WriteRegister(addr, reg, value); break;
            case 0xB000:
                if (reg == 3)
                    WritePpuBankingMode(value);
                else audio.WriteRegister(addr, reg, value);
                break;
            case 0xC000: s.PrgBank8 = (byte)(value & 0x1F); break;
            case 0xD000: chrBanks[reg] = value; break;
            case 0xE000: chrBanks[4 + reg] = value; break;
            case 0xF000: WriteIrqRegister(reg, value); break;
        }
    }

    public override byte ReadPrgRam(ushort addr) => s.RamEnable ? ReadPrgRamOffset((addr - 0x6000) & 0x1FFF) : (byte)0;

    public override void WritePrgRam(ushort addr, byte value)
    {
        if (s.RamEnable)
            WritePrgRamOffset((addr - 0x6000) & 0x1FFF, value);
    }

    public override byte ReadPrgRom(ushort addr)
    {
        if (addr < 0xC000)
            return prg.Span[(s.PrgBank16 * 0x4000 + (addr - 0x8000)) % prg.Length];

        if (addr < 0xE000)
            return prg.Span[(s.PrgBank8 * 0x2000 + (addr - 0xC000)) % prg.Length];

        return prg.Span[prg.Length - 0x2000 + (addr - 0xE000)];
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        int bank = ResolveChrBank(addr);
        return chr.Span[(bank * 0x400 + (addr & 0x03FF)) % chr.Length];
    }

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    public override void StepCpuCycle()
    {
        if (!s.IrqEnable)
            return;

        if (s.IrqCycleMode)
        {
            ClockIrqCounter();
            return;
        }

        s.IrqPrescaler += 3;

        while (s.IrqPrescaler >= 341)
        {
            s.IrqPrescaler -= 341;
            ClockIrqCounter();
        }
    }

    public override bool HasExpansionAudio => true;
    public override bool NeedsCpuCycleStep => s.IrqEnable;

    public override void ResetAudio() => audio.Reset();
    public override void StepAudio() => audio.Step();
    public override float SampleAudio() => audio.Sample();

    protected override void SaveMapperState(BinaryWriter writer)
    {
        writer.Write(chrBanks);
        writer.Write(s.PrgBank16);
        writer.Write(s.PrgBank8);
        writer.Write(s.PpuBankingMode);
        writer.Write(s.RamEnable);
        writer.Write(s.IrqLatch);
        writer.Write(s.IrqCounter);
        writer.Write(s.IrqPrescaler);
        writer.Write(s.IrqEnable);
        writer.Write(s.IrqEnableAfterAck);
        writer.Write(s.IrqCycleMode);
        audio.SaveState(writer);
    }

    protected override void LoadMapperState(BinaryReader reader)
    {
        reader.ReadExactly(chrBanks);
        s.PrgBank16 = reader.ReadByte();
        s.PrgBank8 = reader.ReadByte();
        s.PpuBankingMode = reader.ReadByte();
        s.RamEnable = reader.ReadBoolean();
        s.IrqLatch = reader.ReadByte();
        s.IrqCounter = reader.ReadByte();
        s.IrqPrescaler = reader.ReadInt32();
        s.IrqEnable = reader.ReadBoolean();
        s.IrqEnableAfterAck = reader.ReadBoolean();
        s.IrqCycleMode = reader.ReadBoolean();
        audio.LoadState(reader);
    }

    private int DecodeRegister(ushort addr)
    {
        int a0 = addr & 1;
        int a1 = (addr >> 1) & 1;
        return swapAddressLines ? (a0 << 1) | a1 : (a1 << 1) | a0;
    }

    private void WritePpuBankingMode(byte value)
    {
        s.PpuBankingMode = value;
        s.RamEnable = (value & 0b1000_0000) != 0;
        mirroring = ((value >> 2) & 0b0000_0011) switch
        {
            0 => NesMirroring.Vertical,
            1 => NesMirroring.Horizontal,
            2 => NesMirroring.SingleScreenLow,
            _ => NesMirroring.SingleScreenHigh,
        };
    }

    private int ResolveChrBank(ushort addr)
    {
        int slot = (addr >> 10) & 7;
        int mode = s.PpuBankingMode & 0b0000_0011;
        bool useA10Rule = (s.PpuBankingMode & 0b0010_0000) != 0;

        if (mode == 0)
            return chrBanks[slot];

        if (mode == 1)
        {
            int reg = chrBanks[slot >> 1];
            return useA10Rule ? (reg & 0xFE) | (slot & 1) : reg;
        }

        if (slot < 4)
            return chrBanks[slot];

        int pairReg = chrBanks[4 + ((slot - 4) >> 1)];
        return useA10Rule ? (pairReg & 0xFE) | (slot & 1) : pairReg;
    }

    private void WriteIrqRegister(int reg, byte value)
    {
        switch (reg)
        {
            case 0:
                s.IrqLatch = value;
                break;
            case 1:
                s.IrqEnable = (value & 0b0000_0010) != 0;
                s.IrqEnableAfterAck = (value & 0b0000_0001) != 0;
                s.IrqCycleMode = (value & 0b0000_0100) != 0;

                if (s.IrqEnable)
                {
                    s.IrqCounter = s.IrqLatch;
                    s.IrqPrescaler = 0;
                }

                irqPending = false;
                break;
            case 2:
                s.IrqEnable = s.IrqEnableAfterAck;
                irqPending = false;
                break;
        }
    }

    private void ClockIrqCounter()
    {
        if (s.IrqCounter == 0xFF)
        {
            s.IrqCounter = s.IrqLatch;
            irqPending = true;
        }
        else s.IrqCounter++;
    }

    private struct Vrc6State
    {
        public byte PrgBank16;
        public byte PrgBank8;
        public byte PpuBankingMode;
        public bool RamEnable;
        public byte IrqLatch;
        public byte IrqCounter;
        public int IrqPrescaler;
        public bool IrqEnable;
        public bool IrqEnableAfterAck;
        public bool IrqCycleMode;
    }
}
