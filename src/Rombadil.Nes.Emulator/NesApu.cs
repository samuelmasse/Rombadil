namespace Rombadil;

public class NesApu(NesMapper mapper, List<int> samples, NesRegion region)
{
    private readonly int step1 = region == NesRegion.Pal ? 4157 : 3730;
    private readonly int step2 = region == NesRegion.Pal ? 8314 : 7458;
    private readonly int step3 = region == NesRegion.Pal ? 12471 : 11187;
    private readonly int step4 = region == NesRegion.Pal ? 16628 : 14915;
    private readonly int step5 = region == NesRegion.Pal ? 20783 : 18641;
    private readonly bool hasExpansionAudio = mapper.HasExpansionAudio;

    private NesApuPulse pulse1 = new(false);
    private NesApuPulse pulse2 = new(true);
    private NesApuTriangle triangle = new();
    private NesApuNoise noise = new(region);
    private NesApuDmc dmc = new(mapper, region);

    private bool frameIrq;
    private bool pinFrameIrq;
    private bool pinFrameIrqNext;
    private bool frameFiveStep;
    private bool frameIrqInhibit;
    private int frameCycle;
    private int frameIrqAssertCycles;
    private long cycles;
    private NesApuMixer mixer = NesApuMixer.Create();

    public long Cycles => cycles;
    public bool PendingIrq => pinFrameIrq || dmc.IrqFlag;
    public int ConsumeDmcStallCycles() => dmc.ConsumeStallCycles();

    public NesApu(NesMapper mapper, List<int> samples) : this(mapper, samples, NesRegion.Ntsc) { }

    public void Reset()
    {
        cycles = 0;
        frameIrq = false;
        pinFrameIrq = false;
        pinFrameIrqNext = false;
        frameFiveStep = false;
        frameIrqInhibit = false;
        frameIrqAssertCycles = 0;
        frameCycle = 1;
        mixer.Reset();

        pulse1 = new(false);
        pulse2 = new(true);
        triangle = new();
        noise = new(region);
        dmc = new(mapper, region);
        mapper.ResetAudio();
    }

    public byte ReadStatus()
    {
        var status = PeekStatus();
        frameIrq = false;
        return status;
    }

    public byte PeekStatus()
    {
        byte status = 0;

        if (pulse1.Length > 0) status |= 0b0000_0001;
        if (pulse2.Length > 0) status |= 0b0000_0010;
        if (triangle.Length > 0) status |= 0b0000_0100;
        if (noise.Length > 0) status |= 0b0000_1000;
        if (dmc.Enabled) status |= 0b0001_0000;
        if (frameIrq) status |= 0b0100_0000;
        if (dmc.IrqFlag) status |= 0b1000_0000;

        return status;
    }

    public void WriteRegister(ushort addr, byte value)
    {
        bool atLengthClockCycle = IsAtLengthClockCycle();
        switch (addr)
        {
            case >= 0x4000 and <= 0x4003: pulse1.WriteRegister(addr - 0x4000, value, atLengthClockCycle); break;
            case >= 0x4004 and <= 0x4007: pulse2.WriteRegister(addr - 0x4004, value, atLengthClockCycle); break;
            case >= 0x4008 and <= 0x400B: triangle.WriteRegister(addr - 0x4008, value); break;
            case >= 0x400C and <= 0x400F: noise.WriteRegister(addr - 0x400C, value); break;
            case >= 0x4010 and <= 0x4013: dmc.WriteRegister(addr - 0x4010, value); break;
            case 0x4015: WriteStatus(value); break;
            case 0x4017: WriteFrameCounter(value); break;
        }
    }

    private bool IsAtLengthClockCycle()
    {
        if ((cycles & 1) != 1)
            return false;

        int frame = frameFiveStep ? step5 : step4;
        return frameCycle == step2 || frameCycle == frame + 1;
    }

    public void StepTo(long targetCycles)
    {
        while (cycles < targetCycles)
        {
            if (TryFastSkip(targetCycles))
                continue;

            Step();
        }
    }

    public long NextCpuEventCycle(bool irqMasked)
    {
        if (mapper.NeedsCpuCycleStep || mapper.NeedsReadPrgSync)
            return cycles + 1;

        if (!irqMasked && (frameIrqAssertCycles > 0 || pinFrameIrq || pinFrameIrqNext || frameIrq || dmc.IrqFlag))
            return cycles + 1;

        long nextDmc = dmc.SampleRemaining > 0
            ? cycles + Math.Max(1, dmc.Timer) + (long)dmc.BitCounter * dmc.CurrentRate
            : long.MaxValue;

        if (irqMasked || frameFiveStep || frameIrqInhibit)
            return nextDmc;

        long nextFrame = frameCycle <= step4
            ? cycles + Math.Max(1, (step4 - frameCycle) * 2 - 1)
            : cycles + 1;

        return Math.Min(nextDmc, nextFrame);
    }

    public void Step()
    {
        int frame = frameFiveStep ? step5 : step4;

        if ((cycles & 1) == 0)
        {
            if (frameCycle == frame)
                frameIrqAssertCycles = 3;

            frameCycle++;
        }
        else
        {
            if (frameCycle == step1)
                ClockEnvelopes();
            else if (frameCycle == step2)
            {
                ClockEnvelopes();
                ClockLengthAndSweep();
            }
            else if (frameCycle == step3)
                ClockEnvelopes();
            else if (frameCycle == frame + 1)
            {
                ClockEnvelopes();
                ClockLengthAndSweep();
                frameCycle -= frame;
            }

            pulse1.Step();
            pulse2.Step();
            noise.Step();
        }

        if (frameIrqAssertCycles > 0)
        {
            SetFrameInterruptIfRequired();
            frameIrqAssertCycles--;
        }

        triangle.Step();
        dmc.Step();

        if (hasExpansionAudio)
            mapper.StepAudio();

        if (mapper.NeedsCpuCycleStep)
            mapper.StepCpuCycle();

        pulse1.EndOfCycle();
        pulse2.EndOfCycle();

        pinFrameIrq = pinFrameIrqNext;
        pinFrameIrqNext = frameIrq;

        samples.Add(Sample());
        cycles++;
    }

    private bool TryFastSkip(long targetCycles)
    {
        if (hasExpansionAudio
            || mapper.NeedsCpuCycleStep
            || frameIrqAssertCycles != 0
            || pinFrameIrq != frameIrq
            || pinFrameIrqNext != frameIrq
            || pulse1.HasPendingFlags
            || pulse2.HasPendingFlags)
            return false;

        int maxSkip = (int)Math.Min(targetCycles - cycles, int.MaxValue);
        int maxTri = triangle.TimerCounter;
        if (maxTri < maxSkip) maxSkip = maxTri;

        int maxDmc = dmc.Timer - 1;
        if (maxDmc < maxSkip) maxSkip = maxDmc;

        int maxOdd = Math.Min(pulse1.TimerCounter, Math.Min(pulse2.TimerCounter, noise.TimerCounter));
        int maxOddCycles = (maxOdd << 1) + ((cycles & 1) == 0 ? 1 : 0);
        if (maxOddCycles < maxSkip) maxSkip = maxOddCycles;

        int frame = frameFiveStep ? step5 : step4;
        int maxEven = ComputeSafeFrameEvenSteps(frame);
        int maxFrameCycles = maxEven > 0 ? (maxEven << 1) - 1 : 0;
        if (maxFrameCycles < maxSkip) maxSkip = maxFrameCycles;

        if (maxSkip < 1)
            return false;

        int oddSteps = (int)(((cycles + maxSkip) >> 1) - (cycles >> 1));
        int evenSteps = maxSkip - oddSteps;

        triangle.SkipTimer(maxSkip);
        dmc.SkipTimer(maxSkip);

        if (oddSteps > 0)
        {
            pulse1.SkipTimer(oddSteps);
            pulse2.SkipTimer(oddSteps);
            noise.SkipTimer(oddSteps);
        }

        frameCycle += evenSteps;
        int sample = Sample();
        int oldCount = samples.Count;
        CollectionsMarshal.SetCount(samples, oldCount + maxSkip);
        CollectionsMarshal.AsSpan(samples).Slice(oldCount, maxSkip).Fill(sample);
        cycles += maxSkip;
        return true;
    }

    private int ComputeSafeFrameEvenSteps(int frame)
    {
        int fc = frameCycle;
        if (fc < step1) return step1 - 1 - fc;
        if (fc > step1 && fc < step2) return step2 - 1 - fc;
        if (fc > step2 && fc < step3) return step3 - 1 - fc;
        if (fc > step3 && fc < frame) return frame - 1 - fc;
        return 0;
    }

    private int Sample() => mixer.Mix(
        pulse1.SampleInt(),
        pulse2.SampleInt(),
        triangle.SampleInt(),
        noise.SampleInt(),
        dmc.SampleInt(),
        hasExpansionAudio,
        mapper);

    private void SetFrameInterruptIfRequired()
    {
        if (!frameFiveStep && !frameIrqInhibit)
            frameIrq = true;
    }

    private void WriteStatus(byte value)
    {
        pulse1.Toggle((value & 0b0000_0001) != 0);
        pulse2.Toggle((value & 0b0000_0010) != 0);
        triangle.Toggle((value & 0b0000_0100) != 0);
        noise.Toggle((value & 0b0000_1000) != 0);
        dmc.Toggle((value & 0b0001_0000) != 0);
    }

    private void WriteFrameCounter(byte value)
    {
        frameFiveStep = (value & 0x80) != 0;
        frameIrqInhibit = (value & 0x40) != 0;
        frameCycle = 0;
        frameIrqAssertCycles = 0;

        if (frameIrqInhibit)
            frameIrq = false;

        if (frameFiveStep)
        {
            ClockLengthAndSweep();
            ClockEnvelopes();
        }
    }

    private void ClockLengthAndSweep()
    {
        pulse1.ClockLength();
        pulse2.ClockLength();
        triangle.ClockLength();
        noise.ClockLength();
        pulse1.ClockSweep();
        pulse2.ClockSweep();
    }

    private void ClockEnvelopes()
    {
        pulse1.ClockEnvelope();
        pulse2.ClockEnvelope();
        noise.ClockEnvelope();
        triangle.ClockLinear();
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(frameIrq);
        writer.Write(pinFrameIrq);
        writer.Write(pinFrameIrqNext);
        writer.Write(frameFiveStep);
        writer.Write(frameIrqInhibit);
        writer.Write(frameCycle);
        writer.Write(frameIrqAssertCycles);
        writer.Write(cycles);
        pulse1.SaveState(writer);
        pulse2.SaveState(writer);
        triangle.SaveState(writer);
        noise.SaveState(writer);
        dmc.SaveState(writer);
    }

    public void LoadState(BinaryReader reader)
    {
        frameIrq = reader.ReadBoolean();
        pinFrameIrq = reader.ReadBoolean();
        pinFrameIrqNext = reader.ReadBoolean();
        frameFiveStep = reader.ReadBoolean();
        frameIrqInhibit = reader.ReadBoolean();
        frameCycle = reader.ReadInt32();
        frameIrqAssertCycles = reader.ReadInt32();
        cycles = reader.ReadInt64();
        pulse1.LoadState(reader);
        pulse2.LoadState(reader);
        triangle.LoadState(reader);
        noise.LoadState(reader);
        dmc.LoadState(reader);
        mixer.Reset();
        samples.Clear();
    }
}
