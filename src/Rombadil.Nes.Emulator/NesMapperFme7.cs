namespace Rombadil;

public class NesMapperFme7 : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly byte[] chrBanks = new byte[8];
    private readonly byte[] prgBanks = new byte[3];
    private readonly NesSunsoft5BAudio audio = new();
    private Fme7State s;

    public NesMapperFme7(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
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

        if (addr >= 0x8000 && addr <= 0x9FFF)
            s.Command = (byte)(value & 0x0F);
        else if (addr >= 0xA000 && addr <= 0xBFFF)
            WriteParameter(value);
        else if (addr >= 0xC000 && addr <= 0xDFFF)
            audio.SelectRegister(value);
        else if (addr >= 0xE000)
            audio.WriteData(value);
    }

    public override byte ReadPrgRam(ushort addr)
    {
        int offset = addr & 0x1FFF;

        if (s.PrgRamSelect)
            return s.PrgRamEnable ? ReadPrgRamOffset(s.PrgBank0 * 0x2000 + offset) : (byte)0;

        return prg.Span[(s.PrgBank0 * 0x2000 + offset) % prg.Length];
    }

    public override void WritePrgRam(ushort addr, byte value)
    {
        if (s.PrgRamSelect && s.PrgRamEnable)
            WritePrgRamOffset(s.PrgBank0 * 0x2000 + (addr & 0x1FFF), value);
    }

    public override byte ReadPrgRom(ushort addr)
    {
        int window = (addr - 0x8000) >> 13;
        int offset = addr & 0x1FFF;
        int bankCount = prg.Length / 0x2000;
        int bank = window < 3 ? prgBanks[window] : bankCount - 1;
        return prg.Span[(bank * 0x2000 + offset) % prg.Length];
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        int slot = (addr >> 10) & 7;
        return chr.Span[(chrBanks[slot] * 0x400 + (addr & 0x03FF)) % chr.Length];
    }

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    public override void StepCpuCycle()
    {
        if (!s.IrqCounterEnable)
            return;

        ushort previous = s.IrqCounter;
        s.IrqCounter--;

        if (previous == 0 && s.IrqEnable)
            irqPending = true;
    }

    public override bool HasExpansionAudio => true;
    public override bool NeedsCpuCycleStep => s.IrqCounterEnable;

    public override void ResetAudio() => audio.Reset();
    public override void StepAudio() => audio.Step();
    public override float SampleAudio() => audio.Sample();

    protected override void SaveMapperState(BinaryWriter writer)
    {
        writer.Write(chrBanks);
        writer.Write(prgBanks);
        writer.Write(s.Command);
        writer.Write(s.PrgBank0);
        writer.Write(s.PrgRamSelect);
        writer.Write(s.PrgRamEnable);
        writer.Write(s.IrqEnable);
        writer.Write(s.IrqCounterEnable);
        writer.Write(s.IrqCounter);
        audio.SaveState(writer);
    }

    protected override void LoadMapperState(BinaryReader reader)
    {
        reader.ReadExactly(chrBanks);
        reader.ReadExactly(prgBanks);
        s.Command = reader.ReadByte();
        s.PrgBank0 = reader.ReadByte();
        s.PrgRamSelect = reader.ReadBoolean();
        s.PrgRamEnable = reader.ReadBoolean();
        s.IrqEnable = reader.ReadBoolean();
        s.IrqCounterEnable = reader.ReadBoolean();
        s.IrqCounter = reader.ReadUInt16();
        audio.LoadState(reader);
    }

    private void WriteParameter(byte value)
    {
        if (s.Command <= 7)
        {
            chrBanks[s.Command] = value;
            return;
        }

        switch (s.Command)
        {
            case 8:
                s.PrgBank0 = (byte)(value & 0x3F);
                s.PrgRamSelect = (value & 0b0100_0000) != 0;
                s.PrgRamEnable = (value & 0b1000_0000) != 0;
                break;
            case 9 or 10 or 11:
                prgBanks[s.Command - 9] = (byte)(value & 0x3F);
                break;
            case 12:
                mirroring = (value & 0b0000_0011) switch
                {
                    0 => NesMirroring.Vertical,
                    1 => NesMirroring.Horizontal,
                    2 => NesMirroring.SingleScreenLow,
                    _ => NesMirroring.SingleScreenHigh,
                };
                break;
            case 13:
                s.IrqEnable = (value & 0b0000_0001) != 0;
                s.IrqCounterEnable = (value & 0b1000_0000) != 0;
                irqPending = false;
                break;
            case 14:
                s.IrqCounter = (ushort)((s.IrqCounter & 0xFF00) | value);
                break;
            case 15:
                s.IrqCounter = (ushort)((s.IrqCounter & 0x00FF) | (value << 8));
                break;
        }
    }

    private struct Fme7State
    {
        public byte Command;
        public byte PrgBank0;
        public bool PrgRamSelect;
        public bool PrgRamEnable;
        public bool IrqEnable;
        public bool IrqCounterEnable;
        public ushort IrqCounter;
    }
}
