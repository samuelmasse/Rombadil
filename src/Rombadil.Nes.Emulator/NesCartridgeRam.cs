namespace Rombadil;

internal class NesCartridgeRam(
    int volatileLength,
    int nonVolatileLength,
    NesBatteryRam battery,
    int batteryOffset)
{
    private readonly byte[] volatileData = new byte[volatileLength];

    public int Length => volatileData.Length + nonVolatileLength;

    public byte Read(int index)
    {
        if (Length == 0)
            return 0;

        index %= Length;
        return index < nonVolatileLength
            ? battery.Read(batteryOffset + index)
            : volatileData[index - nonVolatileLength];
    }

    public void Write(int index, byte value)
    {
        if (Length == 0)
            return;

        index %= Length;

        if (index < nonVolatileLength)
            battery.Write(batteryOffset + index, value);
        else volatileData[index - nonVolatileLength] = value;
    }

    public void SaveVolatileState(BinaryWriter writer)
    {
        writer.Write(volatileData.Length);
        writer.Write(volatileData);
    }

    public void LoadVolatileState(BinaryReader reader)
    {
        int len = reader.ReadInt32();

        if (len != volatileData.Length)
            throw new InvalidDataException($"Cartridge RAM size mismatch ({len} vs {volatileData.Length}).");

        reader.ReadExactly(volatileData);
    }
}
