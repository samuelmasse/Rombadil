namespace Rombadil;

public class NesPpuMemory(NesMapper mapper)
{
    private readonly byte[] vram = new byte[0x1000];
    private readonly byte[] palette = new byte[32];

    internal byte[] PaletteRam => palette;

    public byte ReadNametable(ushort addr) => mapper.ReadNametable(vram, addr);

    public void Reset()
    {
        vram.AsSpan().Clear();
        palette.AsSpan().Clear();
    }

    public byte Read(ushort addr)
    {
        addr &= 0x3FFF;
        if (addr < 0x2000)
            return mapper.ReadChr(addr);

        if (addr < 0x3F00)
        {
            if (addr >= 0x3000)
                addr -= 0x1000;
            return mapper.ReadNametable(vram, addr);
        }

        if (addr < 0x4000)
            return ReadPalette(addr);

        return 0;
    }

    public void Write(ushort addr, byte value)
    {
        addr &= 0x3FFF;
        if (addr < 0x2000)
        {
            mapper.WriteChr(addr, value);
            return;
        }

        if (addr < 0x3F00)
        {
            if (addr >= 0x3000)
                addr -= 0x1000;
            mapper.WriteNametable(vram, addr, value);
            return;
        }

        if (addr < 0x4000)
            WritePalette(addr, value);
    }

    public byte ReadPalette(ushort addr)
    {
        int index = addr & 0x1F;
        if ((index & 0x13) == 0x10)
            index &= 0x0F;
        return palette[index];
    }

    public void WritePalette(ushort addr, byte value)
    {
        int index = addr & 0x1F;
        if ((index & 0x13) == 0x10)
            index &= 0x0F;
        palette[index] = value;
    }

    public void SaveState(BinaryWriter writer)
    {
        writer.Write(vram);
        writer.Write(palette);
    }

    public void LoadState(BinaryReader reader)
    {
        reader.ReadExactly(vram);
        reader.ReadExactly(palette);
    }
}
