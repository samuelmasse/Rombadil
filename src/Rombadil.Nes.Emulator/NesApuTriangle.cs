namespace Rombadil;

public class NesApuTriangle
{
    private int length;
    private bool enabled;
    private bool halted;

    private int timerPeriod;
    private int timerCounter;
    private byte linearReload;
    private bool linearControl;
    private bool linearReloadFlag;
    private int sequenceIndex;
    private int linearCounter;
    private int outputLevel;

    public int Length => length;
    internal int TimerCounter => timerCounter;

    internal void SkipTimer(int steps) => timerCounter -= steps;

    public float Sample() => SampleInt();

    internal int SampleInt() => timerPeriod < 2 ? 0 : outputLevel;

    public void WriteRegister(int reg, byte value)
    {
        switch (reg)
        {
            case 0:
                linearControl = (value & 0b1000_0000) != 0;
                linearReload = (byte)(value & 0b0111_1111);
                halted = linearControl;
                break;

            case 2:
                timerPeriod = (timerPeriod & 0x0700) | value;
                break;

            case 3:
                if (enabled)
                    length = NesApuLength.Table[(value >> 3) & 0b0001_1111];
                timerPeriod = (timerPeriod & 0x00FF) | ((value & 0x07) << 8);
                linearReloadFlag = true;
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

    public void ClockLinear()
    {
        if (linearReloadFlag)
            linearCounter = linearReload;
        else if (linearCounter > 0)
            linearCounter--;

        if (!linearControl)
            linearReloadFlag = false;
    }

    public void Step()
    {
        if (timerCounter == 0)
        {
            timerCounter = timerPeriod;
            if (length > 0 && linearCounter > 0 && timerPeriod >= 2)
            {
                sequenceIndex = (sequenceIndex + 1) & 0b0001_1111;
                outputLevel = sequenceIndex < 16 ? 15 - sequenceIndex : sequenceIndex - 16;
            }
        }
        else timerCounter--;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(length);
        writer.Write(enabled);
        writer.Write(halted);
        writer.Write(timerPeriod);
        writer.Write(timerCounter);
        writer.Write(linearReload);
        writer.Write(linearControl);
        writer.Write(linearReloadFlag);
        writer.Write(sequenceIndex);
        writer.Write(linearCounter);
        writer.Write(outputLevel);
    }

    public void LoadState(BinaryReader reader)
    {
        length = reader.ReadInt32();
        enabled = reader.ReadBoolean();
        halted = reader.ReadBoolean();
        timerPeriod = reader.ReadInt32();
        timerCounter = reader.ReadInt32();
        linearReload = reader.ReadByte();
        linearControl = reader.ReadBoolean();
        linearReloadFlag = reader.ReadBoolean();
        sequenceIndex = reader.ReadInt32();
        linearCounter = reader.ReadInt32();
        outputLevel = reader.ReadInt32();
    }
}
