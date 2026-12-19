namespace Rombadil;

public class NesPpu
{
    public const int ScreenWidth = 256;
    public const int ScreenHeight = 240;
    private const int NtscScanlinesPerFrame = 262;
    private const int PalScanlinesPerFrame = 312;
    private const int VBlankStartScanline = 241;
    private const int CyclesPerScanline = 341;
    private const int NmiDelayCycles = 9;
    private const byte CtrlNmiEnable = 0x80;
    private const byte MaskRenderingEnabled = 0x18;
    private const byte StatusSpriteOverflow = 0x20;
    private const byte StatusVBlank = 0x80;

    private readonly NesMapper mapper;
    private readonly Memory<byte> framebuffer;
    private readonly NesPpuMemory memory;
    private readonly NesPpuBackground bg;
    private readonly NesPpuSprite sprites;
    private readonly NesPpuOutput output;
    private readonly NesPpuFastStep fastStep;
    private readonly RegionConfig config;
    private NesPpuState s;
    private bool frameCompleted;

    public long Cycles => s.Cycles;
    public bool PendingNmi => s.NmiPending;
    public byte OamAddr => s.OamAddr;

    public bool ConsumeFrameCompleted()
    {
        bool completed = frameCompleted;
        frameCompleted = false;
        return completed;
    }

    public long NextEventPpuCycle() => fastStep.NextEventPpuCycle(in s, frameCompleted);
    private bool NmiOutput => (s.Ctrl & CtrlNmiEnable) != 0 && (s.Status & StatusVBlank) != 0;
    private bool InVblankNmiSuppressionWindow => s.Scanline == VBlankStartScanline && s.Cycle > 0 && s.Cycle <= 3;
    private bool InVblankClearNmiEnableRace => s.Scanline == config.PreRenderScanline && s.Cycle == 1;

    public NesPpu(NesMapper mapper, Memory<byte> framebuffer) : this(mapper, framebuffer, NesRegion.Ntsc) { }

    public NesPpu(NesMapper mapper, Memory<byte> framebuffer, NesRegion region)
    {
        this.mapper = mapper;
        this.framebuffer = framebuffer;
        bool isPal = region == NesRegion.Pal;
        int scanlinesPerFrame = isPal ? PalScanlinesPerFrame : NtscScanlinesPerFrame;
        config = new()
        {
            IsPal = isPal,
            ScanlinesPerFrame = scanlinesPerFrame,
            PreRenderScanline = scanlinesPerFrame - 1,
            TracksPpuAddress = mapper.TracksPpuAddress,
            TracksScanline = mapper.TracksScanline,
        };
        memory = new NesPpuMemory(mapper);
        bg = new NesPpuBackground(memory, mapper);
        sprites = new NesPpuSprite(mapper);
        output = new NesPpuOutput(memory, bg, sprites);
        fastStep = new NesPpuFastStep(mapper, bg, sprites, output, config.PreRenderScanline);
    }

    public void SetPalette(NesPalettePreset preset) => output.SetPalette(preset);

    public void Reset()
    {
        s.Reset();
        frameCompleted = false;
        memory.Reset();
        bg.Reset();
        sprites.Reset();
        mapper.NotifyPpuCtrl(0);
        mapper.NotifyPpuMask(0);
        output.Clear();
    }

    public bool StepTo(long targetCycles)
    {
        bool completed = false;
        bool rendering = (s.Mask & MaskRenderingEnabled) != 0;

        while (s.Cycles < targetCycles)
        {
            if (fastStep.TryStepSpan(ref s, targetCycles - s.Cycles, rendering))
                continue;

            completed |= Step();
        }

        return completed;
    }

    public bool Step()
    {
        bool rendering = (s.Mask & MaskRenderingEnabled) != 0;
        bool visibleLine = s.Scanline < ScreenHeight;
        bool prerenderLine = s.Scanline == config.PreRenderScanline;
        bool fetchLine = visibleLine || prerenderLine;

        UpdateVBlankAndNmi(prerenderLine);

        if (visibleLine && s.Cycle >= 1 && s.Cycle <= ScreenWidth)
            output.OutputPixel(s.Cycle - 1, s.Scanline, ref s);

        if (visibleLine && s.Cycle == 4 && rendering && config.TracksScanline)
            mapper.NotifyScanline(s.Scanline);

        if (fetchLine && rendering)
            bg.RunPipeline(s.Cycle, prerenderLine, s.Ctrl, s.Cycles);

        RunSpritePipeline(visibleLine, prerenderLine);

        if (fetchLine && rendering && config.TracksPpuAddress)
            NotifySpriteFetchAddress();

        if (visibleLine && s.Cycle >= 1 && s.Cycle <= ScreenWidth)
            sprites.TickShifters();

        bool completed = AdvanceCycleAndScanline(prerenderLine, s.RenderingPreviousCycle);
        s.RenderingPreviousCycle = rendering;

        if (completed || (s.Scanline == config.PreRenderScanline && s.Cycle == CyclesPerScanline - 1))
        {
            output.Present(framebuffer);
            frameCompleted = true;
            return true;
        }

        return false;
    }

    public byte ReadRegister(ushort reg)
    {
        int r = reg & 7;
        byte result = r switch
        {
            2 => ReadStatus(),
            4 => sprites.ReadOam(s.OamAddr),
            7 => bg.ReadData(s.Ctrl, s.Cycles),
            _ => s.DataBus,
        };

        if (r is 2 or 4 or 7)
            s.DataBus = result;

        return result;
    }

    public byte PeekRegister(ushort reg) => (reg & 7) switch
    {
        2 => PeekStatus(),
        4 => sprites.ReadOam(s.OamAddr),
        7 => bg.PeekData(),
        _ => s.DataBus,
    };

    public void WriteRegister(ushort reg, byte value)
    {
        s.DataBus = value;

        switch (reg & 7)
        {
            case 0: WriteCtrl(reg, value); break;
            case 1: WriteMask(reg, value); break;
            case 3: s.OamAddr = value; break;
            case 4: sprites.WriteOam(s.OamAddr, value); s.OamAddr++; break;
            case 5: bg.WriteScroll(value); break;
            case 6: bg.WriteAddr(value, s.Cycles); break;
            case 7: bg.WriteData(s.Ctrl, value, s.Cycles); break;
        }
    }

    public void WriteOam(int index, byte value) => sprites.WriteOam(index, value);
    public void ClearPendingNmi() => s.NmiPending = false;

    public void SaveState(BinaryWriter writer)
    {
        s.SaveState(writer);
        output.SaveState(writer);
        memory.SaveState(writer);
        bg.SaveState(writer);
        sprites.SaveState(writer);
    }

    public void LoadState(BinaryReader reader)
    {
        s.LoadState(reader);
        frameCompleted = false;
        output.LoadState(reader, framebuffer);
        memory.LoadState(reader);
        bg.LoadState(reader);
        sprites.LoadState(reader, s.Scanline, s.Cycle);
    }

    private void UpdateVBlankAndNmi(bool prerenderLine)
    {
        if (s.Scanline == VBlankStartScanline && s.Cycle == 1 && !s.VBlankSuppressed)
        {
            s.Status |= StatusVBlank;

            if ((s.Ctrl & CtrlNmiEnable) != 0)
                s.NmiDelay = NmiDelayCycles;
        }

        if (s.NmiDelay > 0)
        {
            s.NmiDelay--;

            if (s.NmiDelay == 0 && !s.NmiSuppressed)
                s.NmiPending = true;
        }

        if (prerenderLine && s.Cycle == 1)
        {
            s.Status &= 0x1F;
            s.NmiSuppressed = false;
            s.VBlankSuppressed = false;
        }
    }

    private void RunSpritePipeline(bool visibleLine, bool prerenderLine)
    {
        if (visibleLine)
        {
            if (s.Cycle == 1)
                sprites.ClearSecondaryOam();
            else if (s.Cycle == 257)
                EvaluateAndLoadSprites(s.Scanline + 1);
        }

        if (prerenderLine && s.Cycle == 257)
        {
            sprites.ClearSecondaryOam();
            EvaluateAndLoadSprites(0);
        }
    }

    private void EvaluateAndLoadSprites(int targetLine)
    {
        if (sprites.EvaluateForNextLine(targetLine, s.Ctrl))
            s.Status |= StatusSpriteOverflow;

        sprites.LoadShifters(targetLine, s.Ctrl);
    }

    private void NotifySpriteFetchAddress()
    {
        if (s.Cycle < 257 || s.Cycle > 320)
            return;

        int slot = (s.Cycle - 257) >> 3;
        int phase = (s.Cycle - 257) & 7;

        switch (phase)
        {
            case 0: mapper.NotifyPpuAddress(0x2000, s.Cycles); break;
            case 2: mapper.NotifyPpuAddress(0x23C0, s.Cycles); break;
            case 4: mapper.NotifyPpuAddress(sprites.GetPatternAddress(slot), s.Cycles); break;
            case 6: mapper.NotifyPpuAddress((ushort)(sprites.GetPatternAddress(slot) + 8), s.Cycles); break;
        }
    }

    private bool AdvanceCycleAndScanline(bool prerenderLine, bool rendering)
    {
        if (!config.IsPal && prerenderLine && !s.EvenFrame && rendering && s.Cycle == CyclesPerScanline - 2)
        {
            s.Cycles++;
            s.Cycle = 0;
            s.Scanline = 0;
            s.EvenFrame = !s.EvenFrame;
            return true;
        }

        s.Cycle++;
        s.Cycles++;

        if (s.Cycle != CyclesPerScanline)
            return false;

        s.Cycle = 0;
        s.Scanline++;

        if (s.Scanline >= config.ScanlinesPerFrame)
        {
            s.Scanline = 0;
            s.EvenFrame = !s.EvenFrame;
        }
        else if (s.Scanline == 240 && config.TracksScanline)
            mapper.NotifyScanline(s.Scanline);

        return false;
    }

    private byte ReadStatus()
    {
        if (InVblankNmiSuppressionWindow)
        {
            s.NmiSuppressed = true;
            s.VBlankSuppressed = true;
        }

        byte result = PeekStatus();
        bg.ClearWriteToggle();
        s.Status &= 0x7F;
        return result;
    }

    private byte PeekStatus() => (byte)((s.Status & 0xE0) | (s.DataBus & 0x1F));

    private void WriteCtrl(ushort reg, byte value)
    {
        bool prevNmiEnable = (s.Ctrl & CtrlNmiEnable) != 0;
        bool nextNmiEnable = (value & CtrlNmiEnable) != 0;
        s.Ctrl = value;
        bg.WriteCtrlNametable(value);

        if (reg == 0x2000)
            mapper.NotifyPpuCtrl(value);

        if (prevNmiEnable && !nextNmiEnable && InVblankNmiSuppressionWindow)
            s.NmiDelay = 0;

        if (!prevNmiEnable && NmiOutput && !InVblankClearNmiEnableRace)
            s.NmiDelay = NmiDelayCycles;
    }

    private void WriteMask(ushort reg, byte value)
    {
        s.Mask = value;

        if (reg == 0x2001)
            mapper.NotifyPpuMask(value);
    }

    private struct RegionConfig
    {
        public bool IsPal;
        public int ScanlinesPerFrame;
        public int PreRenderScanline;
        public bool TracksPpuAddress;
        public bool TracksScanline;
    }
}
