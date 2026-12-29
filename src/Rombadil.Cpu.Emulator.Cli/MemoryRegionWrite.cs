namespace Rombadil;

/// <summary>Describes an initial byte or word fill applied to 6502 memory before execution.</summary>
internal readonly record struct MemoryRegionWrite(ushort Start, ushort Value, ushort Length);
