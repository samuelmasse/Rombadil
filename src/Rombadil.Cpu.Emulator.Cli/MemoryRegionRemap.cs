namespace Rombadil;

/// <summary>Maps a contiguous 6502 address range from <see cref="SourceStart"/> to <see cref="TargetStart"/>.</summary>
internal readonly record struct MemoryRegionRemap(ushort SourceStart, ushort TargetStart, ushort Length);
