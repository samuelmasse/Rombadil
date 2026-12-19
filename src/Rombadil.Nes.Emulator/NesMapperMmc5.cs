namespace Rombadil;

public class NesMapperMmc5 : NesMapper
{
    private readonly Memory<byte> prg;
    private readonly Memory<byte> chr;
    private readonly byte[] exRam = new byte[0x400];
    private readonly byte[] prgBank = new byte[4];
    private readonly int[] chrBankA = new int[8];
    private readonly int[] chrBankB = new int[4];
    private readonly NesMmc5Audio audio = new();
    private NesMmc5State s = new() { PrgMode = 3, ChrMode = 3 };

    private bool IndependentChrActive => s.Sprite8x16 && s.SubstitutionsEnabled;
    private bool ExtendedAttributesActive => s.ExRamMode == 1 && s.SubstitutionsEnabled;
    public override bool PendingIrq => irqPending || audio.PcmIrqLine;
    public override bool TracksScanline => true;
    public override bool HasExpansionAudio => true;
    public override bool HasCustomBgFetch => true;
    public override bool HasPpuIrqEnabled => s.IrqEnable && s.ScanlineTarget != 0;
    public override bool CanRaisePpuIrqImmediately =>
        s.IrqEnable && s.ScanlineTarget != 0 && (!s.InFrame || s.ScanlineCounter + 1 >= s.ScanlineTarget);
    public override bool NeedsReadPrgSync => audio.PcmReadMode;

    public NesMapperMmc5(
        Memory<byte> prg,
        Memory<byte> chr,
        NesMirroring mirroring,
        NesCartridgeRamSizes ram) : base(ram)
    {
        this.prg = prg;
        this.chr = chr;
        this.mirroring = mirroring;
        s.PrgMask = ComputePow2Mask(prg.Length);
        s.ChrMask = ComputePow2Mask(chr.Length);
        int last8KBank = Math.Max(0, prg.Length / 0x2000 - 1);
        prgBank[3] = (byte)(0x80 | (last8KBank & 0x7F));
    }

    public override void Write(ushort addr, byte value)
    {
        if (addr >= 0x5C00 && addr <= 0x5FFF)
        {
            exRam[addr - 0x5C00] = value;
            return;
        }

        switch (addr)
        {
            case >= 0x5000 and <= 0x5015: audio.WriteRegister(addr, value); break;
            case 0x5100: s.PrgMode = (byte)(value & 0x03); break;
            case 0x5101: s.ChrMode = (byte)(value & 0x03); break;
            case 0x5102: s.PrgRamProtect1 = (byte)(value & 0x03); break;
            case 0x5103: s.PrgRamProtect2 = (byte)(value & 0x03); break;
            case 0x5104: s.ExRamMode = (byte)(value & 0x03); break;
            case 0x5105: s.NtMapping = value; break;
            case 0x5106: s.FillTile = value; break;
            case 0x5107: s.FillAttr = (byte)(value & 0x03); break;
            case 0x5113: s.PrgRamBank = value; break;
            case 0x5114: prgBank[0] = value; break;
            case 0x5115: prgBank[1] = value; break;
            case 0x5116: prgBank[2] = value; break;
            case 0x5117: prgBank[3] = (byte)(value | 0x80); break;
            case 0x5130: s.ChrUpper = (byte)(value & 0x03); break;
            case 0x5203: s.ScanlineTarget = value; break;
            case 0x5204:
                s.IrqEnable = (value & 0x80) != 0;
                irqPending = s.IrqEnable && s.IrqInternalPending;
                break;
            case 0x5205: s.MulA = value; break;
            case 0x5206: s.MulB = value; break;
            default:
                if (addr >= 0x5120 && addr <= 0x5127)
                {
                    chrBankA[addr - 0x5120] = value | (s.ChrUpper << 8);
                    s.ChrIoUsesBankB = false;
                }
                else if (addr >= 0x5128 && addr <= 0x512B)
                {
                    chrBankB[addr - 0x5128] = value | (s.ChrUpper << 8);
                    s.ChrIoUsesBankB = true;
                }
                break;
        }
    }

    public override byte Read(ushort addr)
    {
        if (addr >= 0x4020 && addr <= 0x5FFF)
            return ReadExpansion(addr);

        return addr >= 0x8000 ? ReadPrgRom(addr) : (byte)0;
    }

    public override void WriteExpansion(ushort addr, byte value) => Write(addr, value);
    public override byte ReadExpansion(ushort addr) => ReadExpansionRegister(addr, true);
    public override byte PeekExpansion(ushort addr) => ReadExpansionRegister(addr, false);
    public override byte ReadPrgRom(ushort addr) => ReadPrgBank(addr, true);
    public override byte PeekPrgRom(ushort addr) => ReadPrgBank(addr, false);
    public override byte ReadPrgRam(ushort addr) => ReadRamBank(s.PrgRamBank, addr & 0x1FFF);
    public override void WritePrgRam(ushort addr, byte value) => WriteRamBank(s.PrgRamBank, addr & 0x1FFF, value);
    public override void ClearPendingIrq() => irqPending = false;
    public override void ResetAudio() => audio.Reset();
    public override void StepAudio() => audio.Step();
    public override float SampleAudio() => audio.Sample();
    public override void NotifyPpuCtrl(byte value) => s.Sprite8x16 = (value & 0x20) != 0;

    public override void NotifyPpuMask(byte value)
    {
        bool nextSubstitutionsEnabled = (value & 0x18) != 0;

        if (!nextSubstitutionsEnabled || !s.SubstitutionsEnabled)
            ClearScanlineState();

        s.SubstitutionsEnabled = nextSubstitutionsEnabled;
    }

    public override void NotifyScanline(int scanline)
    {
        if (scanline < 240)
        {
            if (!s.InFrame)
            {
                s.InFrame = true;
                s.ScanlineCounter = 0;
            }
            else
            {
                s.ScanlineCounter = (s.ScanlineCounter + 1) & 0xFF;

                if (s.ScanlineTarget != 0 && s.ScanlineCounter == s.ScanlineTarget)
                    s.IrqInternalPending = true;
            }
        }
        else if (scanline == 240)
            ClearScanlineState();

        irqPending = s.IrqEnable && s.IrqInternalPending;
    }

    public override byte ReadChr(ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        return s.Sprite8x16 && s.ChrIoUsesBankB ? ReadChrFromBankSet(chrBankB, 3, addr) : ReadChrFromBankSet(chrBankA, 7, addr);
    }

    public override void WriteChr(ushort addr, byte value)
    {
        if (chr.Length == 0)
            WriteChrRam(addr, value);
    }

    public override byte ReadChrBg(ushort addr, ushort ntAddr)
    {
        if (ExtendedAttributesActive && chr.Length > 0)
        {
            byte exByte = exRam[ntAddr & 0x3FF];
            int bank = (exByte & 0x3F) | (s.ChrUpper << 6);
            return ReadChrBank(bank, 0x1000, addr & 0x0FFF);
        }

        return IndependentChrActive ? ReadChrFromBankSet(chrBankB, 3, addr) : ReadChrFromBankSet(chrBankA, 7, addr);
    }

    public override byte ReadBgAttribute(ushort ntAddr, byte defaultAttr) =>
        ExtendedAttributesActive ? (byte)((exRam[ntAddr & 0x3FF] >> 6) * 0x55) : defaultAttr;

    public override byte ReadChrSprite(ushort addr, bool is8x16) => ReadChrFromBankSet(chrBankA, 7, addr);

    public override byte ReadNametable(byte[] vram, ushort addr)
    {
        int ntIndex = (addr >> 10) & 3;
        int mode = (s.NtMapping >> (ntIndex * 2)) & 3;
        int offset = addr & 0x3FF;

        return mode switch
        {
            0 => vram[offset],
            1 => vram[0x400 + offset],
            2 => s.ExRamMode <= 1 ? exRam[offset] : (byte)0,
            _ => offset < 0x3C0 ? s.FillTile : (byte)(s.FillAttr * 0x55),
        };
    }

    public override void WriteNametable(byte[] vram, ushort addr, byte value)
    {
        int ntIndex = (addr >> 10) & 3;
        int mode = (s.NtMapping >> (ntIndex * 2)) & 3;
        int offset = addr & 0x3FF;

        switch (mode)
        {
            case 0: vram[offset] = value; break;
            case 1: vram[0x400 + offset] = value; break;
            case 2:
                if (s.ExRamMode <= 1)
                    exRam[offset] = value;
                break;
        }
    }

    protected override void SaveMapperState(BinaryWriter writer)
    {
        s.SaveState(writer, exRam, prgBank, chrBankA, chrBankB);
        audio.SaveState(writer);
    }

    protected override void LoadMapperState(BinaryReader reader)
    {
        s.LoadState(reader, exRam, prgBank, chrBankA, chrBankB);
        audio.LoadState(reader);
    }

    private byte ReadExpansionRegister(ushort addr, bool hasSideEffects)
    {
        if (addr == 0x5010)
            return audio.ReadPcmMode(hasSideEffects);

        if (addr == 0x5015)
            return audio.ReadStatus();

        if (addr == 0x5204)
        {
            byte result = (byte)((s.IrqInternalPending ? 0x80 : 0) | (s.InFrame ? 0x40 : 0));

            if (hasSideEffects)
            {
                s.IrqInternalPending = false;
                irqPending = false;
            }

            return result;
        }

        if (addr == 0x5205)
            return (byte)(s.MulA * s.MulB);

        if (addr == 0x5206)
            return (byte)((s.MulA * s.MulB) >> 8);

        return addr >= 0x5C00 && addr <= 0x5FFF ? exRam[addr - 0x5C00] : (byte)0;
    }

    private void ClearScanlineState()
    {
        s.ScanlineCounter = 0;
        s.InFrame = false;
        s.IrqInternalPending = false;
        irqPending = false;
    }

    private byte ReadPrgBank(ushort addr, bool hasSideEffects)
    {
        int window = (addr - 0x8000) >> 13;
        int offset = addr & 0x1FFF;
        (int bankIdx, bool isRom) = s.PrgMode switch
        {
            0 => ((prgBank[3] & 0x7C) | (window & 0x03), true),
            1 => window < 2
                ? ((prgBank[1] & 0x7E) | (window & 1), (prgBank[1] & 0x80) != 0)
                : ((prgBank[3] & 0x7E) | (window & 1), true),
            2 => window < 2
                ? ((prgBank[1] & 0x7E) | (window & 1), (prgBank[1] & 0x80) != 0)
                : window == 2
                    ? (prgBank[2] & 0x7F, (prgBank[2] & 0x80) != 0)
                    : (prgBank[3] & 0x7F, true),
            _ => (prgBank[window] & 0x7F, window == 3 || (prgBank[window] & 0x80) != 0),
        };

        if (!isRom)
            return ReadRamBank(bankIdx, offset);

        byte result = prg.Span[WrapIndex(bankIdx * 0x2000 + offset, prg.Length, s.PrgMask)];

        if (hasSideEffects && audio.PcmReadMode && addr <= 0xBFFF)
            audio.WritePcmDac(result);

        return result;
    }

    private byte ReadChrFromBankSet(int[] banks, int slotMask, ushort addr)
    {
        if (chr.Length == 0)
            return ReadChrRam(addr);

        (int bank, int bankSize, int offsetInBank) = s.ChrMode switch
        {
            0 => (banks[slotMask], 0x2000, addr & 0x1FFF),
            1 => (slotMask == 7 && addr < 0x1000 ? banks[3] : banks[slotMask], 0x1000, addr & 0x0FFF),
            2 => (banks[(((addr >> 11) & (slotMask >> 1)) * 2) + 1], 0x0800, addr & 0x07FF),
            _ => (banks[(addr >> 10) & slotMask], 0x0400, addr & 0x03FF),
        };

        return ReadChrBank(bank, bankSize, offsetInBank);
    }

    private byte ReadChrBank(int bank, int bankSize, int offsetInBank) =>
        chr.Span[WrapIndex(bank * bankSize + offsetInBank, chr.Length, s.ChrMask)];

    private byte ReadRamBank(int bank, int offset) =>
        PrgRamLength == 0 ? (byte)0 : ReadPrgRamOffset((bank & 0x07) * 0x2000 + offset);

    private void WriteRamBank(int bank, int offset, byte value)
    {
        if (PrgRamLength == 0 || s.PrgRamProtect1 != 0x02 || s.PrgRamProtect2 != 0x01)
            return;

        WritePrgRamOffset((bank & 0x07) * 0x2000 + offset, value);
    }
}
