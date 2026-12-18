namespace Rombadil;

public class NesBatteryRam(int length)
{
    private readonly byte[] data = new byte[length];
    private bool dirty;

    public int Length => data.Length;
    public bool Dirty => dirty;

    public byte Read(int index) => data[index];

    public void Write(int index, byte value)
    {
        if (data[index] == value)
            return;

        data[index] = value;
        dirty = true;
    }

    public void Load(ReadOnlySpan<byte> source)
    {
        if (source.Length != data.Length)
            throw new ArgumentException($"Expected {data.Length} save bytes, received {source.Length}.", nameof(source));

        source.CopyTo(data);
        dirty = false;
    }

    public void CopyTo(Span<byte> destination)
    {
        if (destination.Length != data.Length)
            throw new ArgumentException($"Expected a {data.Length}-byte destination, received {destination.Length}.", nameof(destination));

        data.CopyTo(destination);
    }

    public void MarkClean() => dirty = false;

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(data.Length);
        writer.Write(data);
    }

    public void LoadState(BinaryReader reader)
    {
        int len = reader.ReadInt32();

        if (len != data.Length)
            throw new InvalidDataException($"Battery RAM size mismatch ({len} vs {data.Length}).");

        reader.ReadExactly(data);
        dirty = true;
    }
}
