namespace Rombadil;

/// <summary>Konami VRC6 expansion audio synthesizer (2 pulse channels + 1 sawtooth channel).</summary>
public class NesVrc6Audio
{
    private PulseState pulse1;
    private PulseState pulse2;
    private SawState saw;
    private bool halted;
    private int frequencyShift;

    public void Reset()
    {
        pulse1 = default;
        pulse2 = default;
        saw = default;
        halted = false;
        frequencyShift = 0;
    }

    public void WriteRegister(ushort addr, int reg, byte value)
    {
        switch (addr & 0xF000)
        {
            case 0x9000:
                if (reg == 3)
                    WriteAudioControl(value);
                else WritePulse(ref pulse1, reg, value);
                break;
            case 0xA000:
                WritePulse(ref pulse2, reg, value);
                break;
            case 0xB000:
                WriteSaw(reg, value);
                break;
        }
    }

    public void Step()
    {
        if (halted)
            return;

        StepPulse(ref pulse1, frequencyShift);
        StepPulse(ref pulse2, frequencyShift);
        StepSaw(frequencyShift);
    }

    public float Sample()
    {
        int p1 = SamplePulse(in pulse1);
        int p2 = SamplePulse(in pulse2);
        int sw = saw.Enabled ? saw.Accumulator >> 3 : 0;
        return (p1 + p2 + sw) / 61f * 0.35f;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(halted);
        writer.Write(frequencyShift);
        WritePulseState(writer, in pulse1);
        WritePulseState(writer, in pulse2);
        writer.Write(saw.Enabled);
        writer.Write(saw.Rate);
        writer.Write(saw.Period);
        writer.Write(saw.Timer);
        writer.Write(saw.Step);
        writer.Write(saw.Accumulator);
    }

    public void LoadState(BinaryReader reader)
    {
        halted = reader.ReadBoolean();
        frequencyShift = reader.ReadInt32();
        pulse1 = ReadPulseState(reader);
        pulse2 = ReadPulseState(reader);
        saw.Enabled = reader.ReadBoolean();
        saw.Rate = reader.ReadByte();
        saw.Period = reader.ReadUInt16();
        saw.Timer = reader.ReadUInt16();
        saw.Step = reader.ReadByte();
        saw.Accumulator = reader.ReadByte();
    }

    private void WriteAudioControl(byte value)
    {
        halted = (value & 0b0000_0001) != 0;

        if ((value & 0b0000_0100) != 0)
            frequencyShift = 8;
        else if ((value & 0b0000_0010) != 0)
            frequencyShift = 4;
        else frequencyShift = 0;
    }

    private static void WritePulse(ref PulseState pulse, int reg, byte value)
    {
        switch (reg)
        {
            case 0:
                pulse.IgnoreDuty = (value & 0b1000_0000) != 0;
                pulse.Duty = (byte)((value >> 4) & 0b0000_0111);
                pulse.Volume = (byte)(value & 0b0000_1111);
                break;
            case 1:
                pulse.Period = (ushort)((pulse.Period & 0x0F00) | value);
                break;
            case 2:
                pulse.Period = (ushort)((pulse.Period & 0x00FF) | ((value & 0x0F) << 8));
                pulse.Enabled = (value & 0b1000_0000) != 0;

                if (!pulse.Enabled)
                    pulse.DutyStep = 15;
                break;
        }
    }

    private void WriteSaw(int reg, byte value)
    {
        switch (reg)
        {
            case 0:
                saw.Rate = (byte)(value & 0b0011_1111);
                break;
            case 1:
                saw.Period = (ushort)((saw.Period & 0x0F00) | value);
                break;
            case 2:
                saw.Period = (ushort)((saw.Period & 0x00FF) | ((value & 0x0F) << 8));
                saw.Enabled = (value & 0b1000_0000) != 0;

                if (!saw.Enabled)
                {
                    saw.Accumulator = 0;
                    saw.Step = 0;
                }
                break;
        }
    }

    private static void StepPulse(ref PulseState pulse, int shift)
    {
        if (!pulse.Enabled)
            return;

        if (pulse.Timer == 0)
        {
            pulse.Timer = (ushort)(pulse.Period >> shift);
            pulse.DutyStep = (byte)((pulse.DutyStep - 1) & 0x0F);
        }
        else pulse.Timer--;
    }

    private void StepSaw(int shift)
    {
        if (!saw.Enabled)
            return;

        if (saw.Timer == 0)
        {
            saw.Timer = (ushort)(saw.Period >> shift);
            saw.Step++;

            if (saw.Step == 14)
            {
                saw.Step = 0;
                saw.Accumulator = 0;
            }
            else if ((saw.Step & 1) == 0)
            {
                saw.Accumulator = (byte)(saw.Accumulator + saw.Rate);
            }
        }
        else saw.Timer--;
    }

    private static int SamplePulse(in PulseState pulse)
    {
        if (!pulse.Enabled)
            return 0;

        if (pulse.IgnoreDuty || pulse.DutyStep <= pulse.Duty)
            return pulse.Volume;

        return 0;
    }

    private static void WritePulseState(BinaryWriter writer, in PulseState pulse)
    {
        writer.Write(pulse.Enabled);
        writer.Write(pulse.IgnoreDuty);
        writer.Write(pulse.Duty);
        writer.Write(pulse.Volume);
        writer.Write(pulse.Period);
        writer.Write(pulse.Timer);
        writer.Write(pulse.DutyStep);
    }

    private static PulseState ReadPulseState(BinaryReader reader) => new()
    {
        Enabled = reader.ReadBoolean(),
        IgnoreDuty = reader.ReadBoolean(),
        Duty = reader.ReadByte(),
        Volume = reader.ReadByte(),
        Period = reader.ReadUInt16(),
        Timer = reader.ReadUInt16(),
        DutyStep = reader.ReadByte(),
    };

    private struct PulseState
    {
        public bool Enabled;
        public bool IgnoreDuty;
        public byte Duty;
        public byte Volume;
        public ushort Period;
        public ushort Timer;
        public byte DutyStep;
    }

    private struct SawState
    {
        public bool Enabled;
        public byte Rate;
        public ushort Period;
        public ushort Timer;
        public byte Step;
        public byte Accumulator;
    }
}
