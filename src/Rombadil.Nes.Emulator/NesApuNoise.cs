namespace Rombadil;

public class NesApuNoise(NesRegion region)
{
    private static readonly int[] ntscPeriodTable =
    [
        4, 8, 16, 32, 64, 96, 128, 160,
        202, 254, 380, 508, 762, 1016, 2034, 4068
    ];

    private static readonly int[] palPeriodTable =
    [
        4, 8, 14, 30, 60, 88, 118, 148,
        188, 236, 354, 472, 708, 944, 1890, 3778
    ];

    private readonly int[] periodTable = region == NesRegion.Pal ? palPeriodTable : ntscPeriodTable;
    private int length;
    private bool enabled;
    private bool halted;

    private ushort shiftRegister = 1;
    private bool mode;
    private int timerPeriod;
    private int timerCounter;
    private bool constantVolume;
    private int volumeOrEnvelope;

    private bool envelopeLoop;
    private bool envelopeStart;
    private int envelopeDivider;
    private int envelopeDecayLevel;

    public int Length => length;
    internal int TimerCounter => timerCounter;

    internal void SkipTimer(int steps) => timerCounter -= steps;

    public NesApuNoise() : this(NesRegion.Ntsc) { }

    public float Sample() => SampleInt();

    internal int SampleInt()
    {
        if (length == 0 || (shiftRegister & 1) == 1)
            return 0;

        return constantVolume ? volumeOrEnvelope : envelopeDecayLevel;
    }

    public void WriteRegister(int reg, byte value)
    {
        switch (reg)
        {
            case 0:
                envelopeLoop = (value & 0b0010_0000) != 0;
                constantVolume = (value & 0b0001_0000) != 0;
                volumeOrEnvelope = value & 0b0000_1111;
                halted = envelopeLoop;
                break;

            case 2:
                mode = (value & 0b1000_0000) != 0;
                timerPeriod = periodTable[value & 0b0000_1111] / 2 - 1;
                break;

            case 3:
                if (enabled)
                    length = NesApuLength.Table[(value >> 3) & 0b0001_1111];
                envelopeStart = true;
                break;
        }
    }

    public void Toggle(bool on)
    {
        enabled = on;
        if (!on)
            length = 0;
    }

    public void ClockLength()
    {
        if (!halted && length > 0)
            length--;
    }

    public void ClockEnvelope()
    {
        if (envelopeStart)
        {
            envelopeStart = false;
            envelopeDecayLevel = 15;
            envelopeDivider = volumeOrEnvelope;
        }
        else
        {
            if (envelopeDivider == 0)
            {
                envelopeDivider = volumeOrEnvelope;

                if (envelopeDecayLevel > 0)
                    envelopeDecayLevel--;
                else if (envelopeLoop)
                    envelopeDecayLevel = 15;
            }
            else
            {
                envelopeDivider--;
            }
        }
    }

    public void Step()
    {
        if (timerCounter == 0)
        {
            timerCounter = timerPeriod;

            int bit0 = shiftRegister & 1;
            int bitX = (shiftRegister >> (mode ? 6 : 1)) & 1;
            int feedback = bit0 ^ bitX;

            shiftRegister >>= 1;
            shiftRegister |= (ushort)(feedback << 14);
        }
        else timerCounter--;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(length);
        writer.Write(enabled);
        writer.Write(halted);
        writer.Write(shiftRegister);
        writer.Write(mode);
        writer.Write(timerPeriod);
        writer.Write(timerCounter);
        writer.Write(constantVolume);
        writer.Write(volumeOrEnvelope);
        writer.Write(envelopeLoop);
        writer.Write(envelopeStart);
        writer.Write(envelopeDivider);
        writer.Write(envelopeDecayLevel);
    }

    public void LoadState(BinaryReader reader)
    {
        length = reader.ReadInt32();
        enabled = reader.ReadBoolean();
        halted = reader.ReadBoolean();
        shiftRegister = reader.ReadUInt16();
        mode = reader.ReadBoolean();
        timerPeriod = reader.ReadInt32();
        timerCounter = reader.ReadInt32();
        constantVolume = reader.ReadBoolean();
        volumeOrEnvelope = reader.ReadInt32();
        envelopeLoop = reader.ReadBoolean();
        envelopeStart = reader.ReadBoolean();
        envelopeDivider = reader.ReadInt32();
        envelopeDecayLevel = reader.ReadInt32();
    }
}
