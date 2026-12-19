namespace Rombadil;

internal class NesMmc5Audio
{
    private readonly NesMmc5Pulse pulse1 = new();
    private readonly NesMmc5Pulse pulse2 = new();
    private AudioState s = new() { FrameCycle = 1 };

    private int lastMixKey = -1;
    private float lastSample;

    public bool PcmReadMode => s.PcmReadMode;
    public bool PcmIrqLine => s.PcmIrqPending && s.PcmIrqEnable;

    public void Reset()
    {
        pulse1.Reset();
        pulse2.Reset();
        s = new() { FrameCycle = 1 };
        lastMixKey = -1;
    }

    public void Step()
    {
        if ((s.Cycles & 1) == 0)
        {
            if (s.FrameCycle == 14915)
                s.FrameCycle = 0;

            s.FrameCycle++;
        }
        else
        {
            if (s.FrameCycle is 3730 or 7458 or 11187 or 14915)
                ClockFrame();

            pulse1.Step();
            pulse2.Step();
        }

        s.Cycles++;
    }

    public float Sample()
    {
        int p1 = pulse1.SampleInt();
        int p2 = pulse2.SampleInt();
        int pcm = s.PcmDac;
        int key = p1 | (p2 << 4) | (pcm << 8);

        if (key != lastMixKey)
        {
            lastMixKey = key;
            float pulseMix = p1 + p2;
            float pulseOut = pulseMix == 0f ? 0f : 95.88f / ((8128f / pulseMix) + 100f);
            float pcmMix = pcm / 22638f;
            float pcmOut = pcm == 0 ? 0f : 159.79f / ((1f / pcmMix) + 100f);
            lastSample = pulseOut + pcmOut;
        }

        return lastSample;
    }

    public void WriteRegister(ushort addr, byte value)
    {
        if (addr >= 0x5000 && addr <= 0x5003)
        {
            pulse1.WriteRegister(addr - 0x5000, value);
            return;
        }

        if (addr >= 0x5004 && addr <= 0x5007)
        {
            pulse2.WriteRegister(addr - 0x5004, value);
            return;
        }

        switch (addr)
        {
            case 0x5010:
                s.PcmReadMode = (value & 0x01) != 0;
                s.PcmIrqEnable = (value & 0x80) != 0;
                break;
            case 0x5011:
                if (!s.PcmReadMode)
                    WritePcmDac(value);
                break;
            case 0x5015:
                pulse1.Toggle((value & 0x01) != 0);
                pulse2.Toggle((value & 0x02) != 0);
                break;
        }
    }

    public byte ReadPcmMode(bool hasSideEffects)
    {
        byte result = (byte)((PcmIrqLine ? 0x80 : 0) | (s.PcmReadMode ? 0x01 : 0));

        if (hasSideEffects)
            s.PcmIrqPending = false;

        return result;
    }

    public byte ReadStatus()
    {
        byte result = 0;

        if (pulse1.Length > 0)
            result |= 0x01;

        if (pulse2.Length > 0)
            result |= 0x02;

        return result;
    }

    public void WritePcmDac(byte value)
    {
        if (value == 0)
        {
            s.PcmIrqPending = true;
            return;
        }

        s.PcmDac = value;
        s.PcmIrqPending = false;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(s.PcmReadMode);
        writer.Write(s.PcmIrqEnable);
        writer.Write(s.PcmIrqPending);
        writer.Write(s.PcmDac);
        writer.Write(s.Cycles);
        writer.Write(s.FrameCycle);
        pulse1.SaveState(writer);
        pulse2.SaveState(writer);
    }

    public void LoadState(BinaryReader reader)
    {
        s.PcmReadMode = reader.ReadBoolean();
        s.PcmIrqEnable = reader.ReadBoolean();
        s.PcmIrqPending = reader.ReadBoolean();
        s.PcmDac = reader.ReadByte();
        s.Cycles = reader.ReadInt64();
        s.FrameCycle = reader.ReadInt32();
        pulse1.LoadState(reader);
        pulse2.LoadState(reader);
        lastMixKey = -1;
    }

    private void ClockFrame()
    {
        pulse1.ClockEnvelope();
        pulse2.ClockEnvelope();
        pulse1.ClockLength();
        pulse2.ClockLength();
    }

    private struct AudioState
    {
        public bool PcmReadMode;
        public bool PcmIrqEnable;
        public bool PcmIrqPending;
        public byte PcmDac;
        public long Cycles;
        public int FrameCycle;
    }
}
