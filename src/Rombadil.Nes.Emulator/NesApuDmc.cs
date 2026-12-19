namespace Rombadil;

public class NesApuDmc(NesMapper mapper, NesRegion region)
{
    private const int DmaStallCycles = 4;

    private static readonly int[] ntscRates =
    [
        428, 380, 340, 320, 286, 254, 226, 214,
        190, 160, 142, 128, 106,  84,  72,  54
    ];

    private static readonly int[] palRates =
    [
        398, 354, 316, 298, 276, 236, 210, 198,
        176, 148, 132, 118,  98,  78,  66,  50
    ];

    private readonly int[] rates = region == NesRegion.Pal ? palRates : ntscRates;
    private int pendingStallCycles;

    private bool enabled;
    private bool irqEnable;
    private bool loop;
    private byte rateIndex;
    private ushort sampleAddress;
    private int sampleLength;
    private ushort currentAddress;
    private int sampleRemaining;
    private bool irqFlag;
    private byte sampleBuffer;
    private byte shiftRegister;
    private int bitCounter;
    private byte outputLevel;
    private int timer;
    private bool bufferFilled;
    private bool silence;

    public bool Enabled => enabled;
    public bool IrqFlag => irqFlag;
    internal int Timer => timer;
    internal int SampleRemaining => sampleRemaining;
    internal int BitCounter => bitCounter;
    internal int CurrentRate => rates[rateIndex];

    internal void SkipTimer(int steps) => timer -= steps;

    public NesApuDmc(NesMapper mapper) : this(mapper, NesRegion.Ntsc) { }

    public int ConsumeStallCycles()
    {
        int stall = pendingStallCycles;
        pendingStallCycles = 0;
        return stall;
    }

    public float Sample() => outputLevel;
    internal int SampleInt() => outputLevel;

    public void WriteRegister(int reg, byte value)
    {
        switch (reg)
        {
            case 0:
                irqEnable = (value & 0b1000_0000) != 0;
                loop = (value & 0b0100_0000) != 0;
                rateIndex = (byte)(value & 0b0000_1111);
                if (!irqEnable)
                    irqFlag = false;
                break;

            case 1:
                outputLevel = (byte)(value & 0b0111_1111);
                break;

            case 2:
                sampleAddress = (ushort)(0xC000 + (value << 6));
                break;

            case 3:
                sampleLength = (value << 4) + 1;
                break;
        }
    }

    public void Toggle(bool enable)
    {
        enabled = enable;
        irqFlag = false;

        if (enable)
        {
            if (sampleRemaining == 0)
            {
                currentAddress = sampleAddress;
                sampleRemaining = sampleLength;
            }

            if (!bufferFilled && sampleRemaining > 0)
                FetchDmcSample();
        }
        else sampleRemaining = 0;
    }

    public void Step()
    {
        if (timer > 0)
            timer--;

        if (timer == 0)
        {
            ClockDmcOutput();
            timer = rates[rateIndex];
        }
    }

    private void ClockDmcOutput()
    {
        if (bitCounter == 0)
        {
            bitCounter = 8;
            shiftRegister = sampleBuffer;
            bufferFilled = false;
            FetchDmcSample();
            silence = !bufferFilled;
        }

        if (!silence)
        {
            if ((shiftRegister & 1) != 0)
            {
                if (outputLevel <= 125) outputLevel += 2;
            }
            else
            {
                if (outputLevel >= 2) outputLevel -= 2;
            }
        }

        shiftRegister >>= 1;
        bitCounter--;
    }

    private void FetchDmcSample()
    {
        if (sampleRemaining <= 0)
            return;

        sampleBuffer = mapper.ReadPrgRom(currentAddress);
        currentAddress = currentAddress == 0xFFFF ? (ushort)0x8000 : (ushort)(currentAddress + 1);
        pendingStallCycles += DmaStallCycles;
        bufferFilled = true;
        sampleRemaining--;

        if (sampleRemaining == 0)
        {
            if (loop)
            {
                currentAddress = sampleAddress;
                sampleRemaining = sampleLength;
            }
            else
            {
                if (irqEnable)
                    irqFlag = true;

                enabled = false;
            }
        }
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(pendingStallCycles);
        writer.Write(enabled);
        writer.Write(irqEnable);
        writer.Write(loop);
        writer.Write(rateIndex);
        writer.Write(sampleAddress);
        writer.Write(sampleLength);
        writer.Write(currentAddress);
        writer.Write(sampleRemaining);
        writer.Write(irqFlag);
        writer.Write(sampleBuffer);
        writer.Write(shiftRegister);
        writer.Write(bitCounter);
        writer.Write(outputLevel);
        writer.Write(timer);
        writer.Write(bufferFilled);
        writer.Write(silence);
    }

    public void LoadState(BinaryReader reader)
    {
        pendingStallCycles = reader.ReadInt32();
        enabled = reader.ReadBoolean();
        irqEnable = reader.ReadBoolean();
        loop = reader.ReadBoolean();
        rateIndex = reader.ReadByte();
        sampleAddress = reader.ReadUInt16();
        sampleLength = reader.ReadInt32();
        currentAddress = reader.ReadUInt16();
        sampleRemaining = reader.ReadInt32();
        irqFlag = reader.ReadBoolean();
        sampleBuffer = reader.ReadByte();
        shiftRegister = reader.ReadByte();
        bitCounter = reader.ReadInt32();
        outputLevel = reader.ReadByte();
        timer = reader.ReadInt32();
        bufferFilled = reader.ReadBoolean();
        silence = reader.ReadBoolean();
    }
}
