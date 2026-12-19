namespace Rombadil;

public class NesApuPulse(bool isSecondChannel)
{
    private static readonly byte[] dutyMasks = [0b0000_0010, 0b0000_0110, 0b0001_1110, 0b1111_1001];

    private int length;
    private bool enabled;
    private bool halted;

    private bool pendingHalt;
    private bool pendingHaltValue;
    private bool pendingReload;
    private byte pendingReloadValue;
    private bool lengthClockedThisStep;
    private bool lengthWasNonZeroBeforeClock;

    private int duty;
    private int dutyStep;
    private int timerPeriod;
    private int timerCounter;
    private bool constantVolume;
    private int volumeOrEnvelope;

    private bool envelopeLoop;
    private bool envelopeStart;
    private int envelopeDivider;
    private int envelopeDecayLevel;

    private bool sweepEnabled;
    private int sweepPeriod;
    private bool sweepNegate;
    private int sweepShift;
    private int sweepDivider;
    private bool sweepReload;

    public int Length => length;
    internal int TimerCounter => timerCounter;
    internal bool HasPendingFlags => pendingHalt || pendingReload || lengthClockedThisStep || lengthWasNonZeroBeforeClock;

    internal void SkipTimer(int steps) => timerCounter -= steps;

    public float Sample() => SampleInt();

    internal int SampleInt()
    {
        if (length == 0 || IsSweepMuted())
            return 0;

        if (((dutyMasks[duty] >> dutyStep) & 1) == 0)
            return 0;

        return constantVolume ? volumeOrEnvelope : envelopeDecayLevel;
    }

    public void WriteRegister(int reg, byte value, bool atLengthClockCycle)
    {
        switch (reg)
        {
            case 0:
                duty = (value & 0b1100_0000) >> 6;
                envelopeLoop = (value & 0b0010_0000) != 0;
                constantVolume = (value & 0b0001_0000) != 0;
                volumeOrEnvelope = value & 0b0000_1111;
                pendingHalt = true;
                pendingHaltValue = envelopeLoop;
                break;

            case 1:
                sweepEnabled = (value & 0b1000_0000) != 0;
                sweepPeriod = (value & 0b0111_0000) >> 4;
                sweepNegate = (value & 0b0000_1000) != 0;
                sweepShift = value & 0b0000_0111;
                sweepReload = true;
                break;

            case 2:
                timerPeriod = (timerPeriod & 0b111_0000_0000) | (value & 0b0000_1111_1111);
                break;

            case 3:
                if (enabled)
                {
                    if (atLengthClockCycle)
                    {
                        pendingReload = true;
                        pendingReloadValue = value;
                    }
                    else length = NesApuLength.Table[(value & 0b1111_1000) >> 3];
                }
                timerPeriod = (timerPeriod & 0b0000_1111_1111) | ((value & 0b0000_0111) << 8);
                dutyStep = 0;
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
        {
            length--;
            lengthWasNonZeroBeforeClock = true;
        }
        lengthClockedThisStep = true;
    }

    public void EndOfCycle()
    {
        if (pendingHalt)
        {
            halted = pendingHaltValue;
            pendingHalt = false;
        }
    }

    public void ClockSweep()
    {
        int target = SweepTargetPeriod();
        bool muted = IsSweepMuted();

        if (sweepDivider == 0 && sweepEnabled && sweepShift > 0 && !muted)
            timerPeriod = target;

        if (sweepDivider == 0 || sweepReload)
        {
            sweepDivider = sweepPeriod;
            sweepReload = false;
        }
        else sweepDivider--;
    }

    private int SweepTargetPeriod()
    {
        int delta = timerPeriod >> sweepShift;
        return sweepNegate
            ? timerPeriod - (isSecondChannel ? delta : delta + 1)
            : timerPeriod + delta;
    }

    private bool IsSweepMuted() => timerPeriod < 8 || (!sweepNegate && SweepTargetPeriod() > 0b0111_1111_1111);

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
            dutyStep = (dutyStep + 1) & 0b0111;
        }
        else timerCounter--;

        if (pendingReload)
        {
            if (!(lengthClockedThisStep && lengthWasNonZeroBeforeClock))
                length = NesApuLength.Table[(pendingReloadValue & 0b1111_1000) >> 3];
            pendingReload = false;
        }

        lengthClockedThisStep = false;
        lengthWasNonZeroBeforeClock = false;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(length);
        writer.Write(enabled);
        writer.Write(halted);
        writer.Write(pendingHalt);
        writer.Write(pendingHaltValue);
        writer.Write(pendingReload);
        writer.Write(pendingReloadValue);
        writer.Write(lengthClockedThisStep);
        writer.Write(lengthWasNonZeroBeforeClock);
        writer.Write(duty);
        writer.Write(dutyStep);
        writer.Write(timerPeriod);
        writer.Write(timerCounter);
        writer.Write(constantVolume);
        writer.Write(volumeOrEnvelope);
        writer.Write(envelopeLoop);
        writer.Write(envelopeStart);
        writer.Write(envelopeDivider);
        writer.Write(envelopeDecayLevel);
        writer.Write(sweepEnabled);
        writer.Write(sweepPeriod);
        writer.Write(sweepNegate);
        writer.Write(sweepShift);
        writer.Write(sweepDivider);
        writer.Write(sweepReload);
    }

    public void LoadState(BinaryReader reader)
    {
        length = reader.ReadInt32();
        enabled = reader.ReadBoolean();
        halted = reader.ReadBoolean();
        pendingHalt = reader.ReadBoolean();
        pendingHaltValue = reader.ReadBoolean();
        pendingReload = reader.ReadBoolean();
        pendingReloadValue = reader.ReadByte();
        lengthClockedThisStep = reader.ReadBoolean();
        lengthWasNonZeroBeforeClock = reader.ReadBoolean();
        duty = reader.ReadInt32();
        dutyStep = reader.ReadInt32();
        timerPeriod = reader.ReadInt32();
        timerCounter = reader.ReadInt32();
        constantVolume = reader.ReadBoolean();
        volumeOrEnvelope = reader.ReadInt32();
        envelopeLoop = reader.ReadBoolean();
        envelopeStart = reader.ReadBoolean();
        envelopeDivider = reader.ReadInt32();
        envelopeDecayLevel = reader.ReadInt32();
        sweepEnabled = reader.ReadBoolean();
        sweepPeriod = reader.ReadInt32();
        sweepNegate = reader.ReadBoolean();
        sweepShift = reader.ReadInt32();
        sweepDivider = reader.ReadInt32();
        sweepReload = reader.ReadBoolean();
    }
}
