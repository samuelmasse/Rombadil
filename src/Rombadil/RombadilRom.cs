namespace Rombadil;

/// <summary>Validated NES ROM payload and derived metadata bound to an active emulation session.</summary>
[Rombadil]
public record RombadilRom(
    string DisplayName,
    string? SourcePath,
    byte[] Bytes,
    NesRomHeader Header,
    string Sha256Hex)
{
    public static RombadilRom FromBytes(string displayName, string? sourcePath, byte[] bytes, NesRomHeader header) =>
        new(displayName, sourcePath, bytes, header, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
}
