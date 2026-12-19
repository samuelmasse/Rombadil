namespace Rombadil;

public class NesPpuBackground(NesPpuMemory memory, NesMapper mapper)
{
    private const byte CtrlVramIncrement = 0x04;
    private const byte CtrlBgPatternTable = 0x10;

    private readonly bool tracksPpuAddress = mapper.TracksPpuAddress;
    private readonly bool hasCustomBgFetch = mapper.HasCustomBgFetch;

    private ushort v;
    private ushort t;
    private byte fineX;
    private bool writeToggle;
    private byte readBuffer;
    private byte nametableLatch;
    private byte attributeLatch;
    private ushort lastNtAddr;
    private byte bgPatternLowLatch;
    private byte bgPatternHighLatch;
    private ushort bgPatternLowShift;
    private ushort bgPatternHighShift;
    private byte attributeLowShift;
    private byte attributeHighShift;
    private bool attributeLowLatch;
    private bool attributeHighLatch;

    public ushort Address => v;
    public int FineX => fineX;

    public void Reset()
    {
        v = 0;
        t = 0;
        fineX = 0;
        writeToggle = false;
        readBuffer = 0;
        nametableLatch = 0;
        attributeLatch = 0;
        bgPatternLowLatch = 0;
        bgPatternHighLatch = 0;
        bgPatternLowShift = 0;
        bgPatternHighShift = 0;
        attributeLowShift = 0;
        attributeHighShift = 0;
        attributeLowLatch = false;
        attributeHighLatch = false;
    }

    public void RunPipeline(int cycle, bool prerenderLine, byte ctrl, long ppuCycle)
    {
        bool inActiveFetch = cycle >= 1 && cycle <= 256;
        bool inPrefetch = cycle >= 321 && cycle <= 336;

        if (inActiveFetch || inPrefetch)
        {
            ShiftRegisters();

            switch ((cycle - 1) & 7)
            {
                case 0: FetchNametableByte(ppuCycle); break;
                case 2: FetchAttributeByte(ppuCycle); break;
                case 4: FetchPatternLow(ctrl, ppuCycle); break;
                case 6: FetchPatternHigh(ctrl, ppuCycle); break;
                case 7: ReloadShifters(); IncrementCoarseX(); break;
            }
        }

        if (cycle == 256)
            IncrementY();

        if (cycle == 257)
            CopyHorizontalFromT();

        if (prerenderLine && cycle >= 280 && cycle <= 304)
            CopyVerticalFromT();
    }

    public void StepActiveCycle(int cycle, byte ctrl, long ppuCycle)
    {
        ShiftRegisters();

        switch ((cycle - 1) & 7)
        {
            case 0: FetchNametableByte(ppuCycle); break;
            case 2: FetchAttributeByte(ppuCycle); break;
            case 4: FetchPatternLow(ctrl, ppuCycle); break;
            case 6: FetchPatternHigh(ctrl, ppuCycle); break;
            case 7: ReloadShifters(); IncrementCoarseX(); break;
        }

        if (cycle == 256)
            IncrementY();
    }

    public void SampleTile8(int fineX, out int pLo, out int pHi, out int aLo, out int aHi)
    {
        int shift = 8 - fineX;
        pLo = (bgPatternLowShift >> shift) & 0xFF;
        pHi = (bgPatternHighShift >> shift) & 0xFF;
        aLo = (((attributeLowShift << 8) | (attributeLowLatch ? 0xFF : 0x00)) >> shift) & 0xFF;
        aHi = (((attributeHighShift << 8) | (attributeHighLatch ? 0xFF : 0x00)) >> shift) & 0xFF;
    }

    public void StepTile8(int startCycle, byte ctrl, long ppuCycle, bool tracksScanline, int scanline)
    {
        FetchNametableByte(ppuCycle);
        FetchAttributeByte(ppuCycle + 2);

        if (startCycle == 1 && tracksScanline)
            mapper.NotifyScanline(scanline);

        FetchPatternLow(ctrl, ppuCycle + 4);
        FetchPatternHigh(ctrl, ppuCycle + 6);
        AdvanceTileShifters();

        if (startCycle == 249)
            IncrementY();
    }

    public void StepPrefetchTile8(byte ctrl, long ppuCycle)
    {
        FetchNametableByte(ppuCycle);
        FetchAttributeByte(ppuCycle + 2);
        FetchPatternLow(ctrl, ppuCycle + 4);
        FetchPatternHigh(ctrl, ppuCycle + 6);
        AdvanceTileShifters();
    }

    public int SamplePixelPacked(int bgBit, int attrBit)
    {
        int pixel = (((bgPatternHighShift >> bgBit) & 1) << 1) | ((bgPatternLowShift >> bgBit) & 1);
        if (pixel == 0)
            return 0;

        int palette = (((attributeHighShift >> attrBit) & 1) << 1) | ((attributeLowShift >> attrBit) & 1);
        return (palette << 2) | pixel;
    }

    public void WriteCtrlNametable(byte value) => t = (ushort)((t & 0xF3FF) | ((value & 0x03) << 10));

    public void WriteScroll(byte value)
    {
        if (!writeToggle)
        {
            t = (ushort)((t & 0xFFE0) | (value >> 3));
            fineX = (byte)(value & 0x07);
        }
        else
        {
            t = (ushort)((t & 0x8FFF) | ((value & 0x07) << 12));
            t = (ushort)((t & 0xFC1F) | ((value & 0xF8) << 2));
        }
        writeToggle = !writeToggle;
    }

    public void WriteAddr(byte value, long ppuCycle)
    {
        if (!writeToggle)
            t = (ushort)((t & 0x00FF) | ((value & 0x3F) << 8));
        else
        {
            t = (ushort)((t & 0xFF00) | value);
            v = t;
            mapper.NotifyPpuAddress((ushort)(v & 0x3FFF), ppuCycle);
        }

        writeToggle = !writeToggle;
    }

    public void ClearWriteToggle() => writeToggle = false;

    public byte ReadData(byte ctrl, long ppuCycle)
    {
        byte result;

        if (v < 0x3F00)
        {
            result = readBuffer;
            readBuffer = memory.Read(v);
        }
        else
        {
            result = memory.Read(v);
            readBuffer = memory.Read((ushort)(v - 0x1000));
        }

        v = (ushort)((v + ((ctrl & CtrlVramIncrement) != 0 ? 32 : 1)) & 0x3FFF);
        mapper.NotifyPpuAddress(v, ppuCycle);
        return result;
    }

    public byte PeekData()
    {
        if (v < 0x3F00)
            return readBuffer;
        return memory.Read(v);
    }

    public void WriteData(byte ctrl, byte value, long ppuCycle)
    {
        memory.Write(v, value);
        v = (ushort)((v + ((ctrl & CtrlVramIncrement) != 0 ? 32 : 1)) & 0x3FFF);
        mapper.NotifyPpuAddress(v, ppuCycle);
    }

    private void FetchNametableByte(long ppuCycle)
    {
        lastNtAddr = (ushort)(0x2000 | (v & 0x0FFF));
        if (tracksPpuAddress)
            mapper.NotifyPpuAddress(lastNtAddr, ppuCycle);
        nametableLatch = memory.ReadNametable(lastNtAddr);
    }

    private void FetchAttributeByte(long ppuCycle)
    {
        ushort addr = (ushort)(0x23C0 | (v & 0x0C00) | ((v >> 4) & 0x38) | ((v >> 2) & 0x07));
        if (tracksPpuAddress)
            mapper.NotifyPpuAddress(addr, ppuCycle);
        byte raw = memory.ReadNametable(addr);
        attributeLatch = hasCustomBgFetch ? mapper.ReadBgAttribute(lastNtAddr, raw) : raw;
    }

    private void FetchPatternLow(byte ctrl, long ppuCycle)
    {
        int patternTable = (ctrl & CtrlBgPatternTable) != 0 ? 0x1000 : 0;
        int fineY = (v >> 12) & 7;
        ushort addr = (ushort)(patternTable + nametableLatch * 16 + fineY);
        if (tracksPpuAddress)
            mapper.NotifyPpuAddress(addr, ppuCycle);
        bgPatternLowLatch = hasCustomBgFetch ? mapper.ReadChrBg(addr, lastNtAddr) : mapper.ReadChr(addr);
    }

    private void FetchPatternHigh(byte ctrl, long ppuCycle)
    {
        int patternTable = (ctrl & CtrlBgPatternTable) != 0 ? 0x1000 : 0;
        int fineY = (v >> 12) & 7;
        ushort addr = (ushort)(patternTable + nametableLatch * 16 + fineY + 8);
        if (tracksPpuAddress)
            mapper.NotifyPpuAddress(addr, ppuCycle);
        bgPatternHighLatch = hasCustomBgFetch ? mapper.ReadChrBg(addr, lastNtAddr) : mapper.ReadChr(addr);
    }

    private void ShiftRegisters()
    {
        bgPatternLowShift <<= 1;
        bgPatternHighShift <<= 1;
        attributeLowShift = (byte)((attributeLowShift << 1) | (attributeLowLatch ? 1 : 0));
        attributeHighShift = (byte)((attributeHighShift << 1) | (attributeHighLatch ? 1 : 0));
    }

    private void AdvanceTileShifters()
    {
        bgPatternLowShift = (ushort)(bgPatternLowShift << 8);
        bgPatternHighShift = (ushort)(bgPatternHighShift << 8);
        attributeLowShift = attributeLowLatch ? (byte)0xFF : (byte)0x00;
        attributeHighShift = attributeHighLatch ? (byte)0xFF : (byte)0x00;
        ReloadShifters();
        IncrementCoarseX();
    }

    private void ReloadShifters()
    {
        bgPatternLowShift = (ushort)((bgPatternLowShift & 0xFF00) | bgPatternLowLatch);
        bgPatternHighShift = (ushort)((bgPatternHighShift & 0xFF00) | bgPatternHighLatch);
        int attributeShift = ((v >> 4) & 4) | (v & 2);
        int paletteIndex = (attributeLatch >> attributeShift) & 3;
        attributeLowLatch = (paletteIndex & 1) != 0;
        attributeHighLatch = (paletteIndex & 2) != 0;
    }

    private void IncrementCoarseX()
    {
        if ((v & 0x001F) == 31)
        {
            v &= 0xFFE0;
            v ^= 0x0400;
        }
        else
            v++;
    }

    private void IncrementY()
    {
        if ((v & 0x7000) != 0x7000)
        {
            v += 0x1000;
            return;
        }

        v &= 0x8FFF;
        int y = (v & 0x03E0) >> 5;
        if (y == 29)
        {
            y = 0;
            v ^= 0x0800;
        }
        else if (y == 31)
            y = 0;
        else
            y++;
        v = (ushort)((v & 0xFC1F) | (y << 5));
    }

    private void CopyHorizontalFromT() => v = (ushort)((v & 0xFBE0) | (t & 0x041F));
    private void CopyVerticalFromT() => v = (ushort)((v & 0x841F) | (t & 0x7BE0));

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(v);
        writer.Write(t);
        writer.Write(fineX);
        writer.Write(writeToggle);
        writer.Write(readBuffer);
        writer.Write(nametableLatch);
        writer.Write(attributeLatch);
        writer.Write(lastNtAddr);
        writer.Write(bgPatternLowLatch);
        writer.Write(bgPatternHighLatch);
        writer.Write(bgPatternLowShift);
        writer.Write(bgPatternHighShift);
        writer.Write(attributeLowShift);
        writer.Write(attributeHighShift);
        writer.Write(attributeLowLatch);
        writer.Write(attributeHighLatch);
    }

    public void LoadState(BinaryReader reader)
    {
        v = reader.ReadUInt16();
        t = reader.ReadUInt16();
        fineX = reader.ReadByte();
        writeToggle = reader.ReadBoolean();
        readBuffer = reader.ReadByte();
        nametableLatch = reader.ReadByte();
        attributeLatch = reader.ReadByte();
        lastNtAddr = reader.ReadUInt16();
        bgPatternLowLatch = reader.ReadByte();
        bgPatternHighLatch = reader.ReadByte();
        bgPatternLowShift = reader.ReadUInt16();
        bgPatternHighShift = reader.ReadUInt16();
        attributeLowShift = reader.ReadByte();
        attributeHighShift = reader.ReadByte();
        attributeLowLatch = reader.ReadBoolean();
        attributeHighLatch = reader.ReadBoolean();
    }
}
