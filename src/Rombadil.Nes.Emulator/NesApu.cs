namespace Rombadil;

public class NesApu(NesMapper mapper, List<int> samples, NesRegion region)
{
    private readonly int step1 = region == NesRegion.Pal ? 4157 : 3730;
    private readonly int step2 = region == NesRegion.Pal ? 8314 : 7458;
    private readonly int step3 = region == NesRegion.Pal ? 12471 : 11187;
    private readonly int step4 = region == NesRegion.Pal ? 16628 : 14915;
    private readonly int step5 = region == NesRegion.Pal ? 20783 : 18641;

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
        if ((cycles % 2) != 1)
            return false;

        int frame = frameFiveStep ? step5 : step4;
        return frameCycle == step2 || frameCycle == frame + 1;
    }

    public void Step()
    {
        int frame = frameFiveStep ? step5 : step4;

        if (cycles % 2 == 0)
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
        mapper.StepAudio();
        mapper.StepCpuCycle();

        pulse1.EndOfCycle();
        pulse2.EndOfCycle();

        pinFrameIrq = pinFrameIrqNext;
        pinFrameIrqNext = frameIrq;

        samples.Add(Sample());
        cycles++;
    }

    private int Sample()
    {
        float p1 = pulse1.Sample();
        float p2 = pulse2.Sample();
        float tri = triangle.Sample();
        float noi = noise.Sample();
        float dm = dmc.Sample();

        float pulseMix = p1 + p2;
        float pulseOut = pulseMix == 0
            ? 0
            : 95.88f / ((8128f / pulseMix) + 100f);

        float tndMix = tri / 8227f + noi / 12241f + dm / 22638f;
        float tndOut = tndMix == 0
            ? 0
            : 159.79f / ((1f / tndMix) + 100f);

        float output = pulseOut + tndOut + mapper.SampleAudio();
        return (int)(Math.Clamp(output, 0f, 1f) * short.MaxValue);
    }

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
        samples.Clear();
    }
}
