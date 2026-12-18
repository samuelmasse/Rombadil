namespace Rombadil;

/// <summary>Sunsoft 5B 3-channel square-wave expansion audio synthesizer (YM2149F subset).</summary>
public class NesSunsoft5BAudio
{
    private static readonly float[] volumeTable = CreateVolumeTable();

    private readonly ushort[] periods = new ushort[3];
    private readonly ushort[] timers = new ushort[3];
    private readonly byte[] volumes = new byte[3];
    private readonly bool[] outputs = new bool[3];
    private byte selectedRegister;
    private byte disableMask = 0x3F;
    private int prescaler;

    public void Reset()
    {
        periods.AsSpan().Clear();
        timers.AsSpan().Clear();
        volumes.AsSpan().Clear();
        outputs.AsSpan().Clear();
        selectedRegister = 0;
        disableMask = 0x3F;
        prescaler = 0;
    }

    public void SelectRegister(byte value) => selectedRegister = (byte)(value & 0x0F);

    public void WriteData(byte value)
    {
        switch (selectedRegister)
        {
            case 0: periods[0] = (ushort)((periods[0] & 0x0F00) | value); break;
            case 1: periods[0] = (ushort)((periods[0] & 0x00FF) | ((value & 0x0F) << 8)); break;
            case 2: periods[1] = (ushort)((periods[1] & 0x0F00) | value); break;
            case 3: periods[1] = (ushort)((periods[1] & 0x00FF) | ((value & 0x0F) << 8)); break;
            case 4: periods[2] = (ushort)((periods[2] & 0x0F00) | value); break;
            case 5: periods[2] = (ushort)((periods[2] & 0x00FF) | ((value & 0x0F) << 8)); break;
            case 7: disableMask = value; break;
            case 8: volumes[0] = (byte)(value & 0x0F); break;
            case 9: volumes[1] = (byte)(value & 0x0F); break;
            case 10: volumes[2] = (byte)(value & 0x0F); break;
        }
    }

    public void Step()
    {
        prescaler++;

        if (prescaler < 16)
            return;

        prescaler = 0;

        for (int i = 0; i < 3; i++)
        {
            if (timers[i] == 0)
            {
                timers[i] = periods[i] > 0 ? (ushort)(periods[i] - 1) : (ushort)0;
                outputs[i] = !outputs[i];
            }
            else timers[i]--;
        }
    }

    public float Sample()
    {
        float sum = 0;

        for (int i = 0; i < 3; i++)
        {
            bool toneDisabled = ((disableMask >> i) & 1) != 0;

            if (toneDisabled || outputs[i])
                sum += volumeTable[volumes[i]];
        }

        return sum * 0.25f;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(selectedRegister);
        writer.Write(disableMask);
        writer.Write(prescaler);

        for (int i = 0; i < 3; i++)
        {
            writer.Write(periods[i]);
            writer.Write(timers[i]);
            writer.Write(volumes[i]);
            writer.Write(outputs[i]);
        }
    }

    public void LoadState(BinaryReader reader)
    {
        selectedRegister = reader.ReadByte();
        disableMask = reader.ReadByte();
        prescaler = reader.ReadInt32();

        for (int i = 0; i < 3; i++)
        {
            periods[i] = reader.ReadUInt16();
            timers[i] = reader.ReadUInt16();
            volumes[i] = reader.ReadByte();
            outputs[i] = reader.ReadBoolean();
        }
    }

    private static float[] CreateVolumeTable()
    {
        var table = new float[16];

        for (int i = 1; i < 16; i++)
            table[i] = (float)Math.Pow(10.0, (i - 15) * 3.0 / 20.0);

        return table;
    }
}
