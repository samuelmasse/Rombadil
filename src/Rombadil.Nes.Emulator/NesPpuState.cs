namespace Rombadil;

internal struct NesPpuState
{
    public long Cycles;
    public int Cycle;
    public int Scanline;
    public bool EvenFrame;
    public byte Ctrl;
    public byte Mask;
    public byte Status;
    public byte DataBus;
    public byte OamAddr;
    public int NmiDelay;
    public bool NmiPending;
    public bool NmiSuppressed;
    public bool VBlankSuppressed;
    public bool RenderingPreviousCycle;

    public void Reset()
    {
        this = new() { EvenFrame = true };
    }

    public readonly void SaveState(BinaryWriter writer)
    {
        writer.Write(Cycles);
        writer.Write(Cycle);
        writer.Write(Scanline);
        writer.Write(EvenFrame);
        writer.Write(Ctrl);
        writer.Write(Mask);
        writer.Write(Status);
        writer.Write(DataBus);
        writer.Write(OamAddr);
        writer.Write(NmiDelay);
        writer.Write(NmiPending);
        writer.Write(NmiSuppressed);
        writer.Write(VBlankSuppressed);
        writer.Write(RenderingPreviousCycle);
    }

    public void LoadState(BinaryReader reader)
    {
        Cycles = reader.ReadInt64();
        Cycle = reader.ReadInt32();
        Scanline = reader.ReadInt32();
        EvenFrame = reader.ReadBoolean();
        Ctrl = reader.ReadByte();
        Mask = reader.ReadByte();
        Status = reader.ReadByte();
        DataBus = reader.ReadByte();
        OamAddr = reader.ReadByte();
        NmiDelay = reader.ReadInt32();
        NmiPending = reader.ReadBoolean();
        NmiSuppressed = reader.ReadBoolean();
        VBlankSuppressed = reader.ReadBoolean();
        RenderingPreviousCycle = reader.ReadBoolean();
    }
}
