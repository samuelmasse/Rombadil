namespace Rombadil;

/// <summary>Loads and validates NES ROM images from <c>.nes</c> files or <c>.zip</c> archives.</summary>
[Root]
public class RombadilRomLoader
{
    public const long MaxRomBytes = 64L * 1024 * 1024;

    public bool TryLoadFromPath(string path, [NotNullWhen(true)] out RombadilRom? rom, [NotNullWhen(false)] out string? error)
    {
        rom = null;

        if (string.IsNullOrWhiteSpace(path))
        {
            error = "No ROM file path was specified.";
            return false;
        }

        string fullPath = Path.GetFullPath(path);

        if (!File.Exists(fullPath))
        {
            error = $"ROM file not found: {Path.GetFileName(fullPath)}";
            return false;
        }

        var info = new FileInfo(fullPath);

        if (info.Length == 0)
        {
            error = $"ROM file is empty: {Path.GetFileName(fullPath)}";
            return false;
        }

        if (info.Length > MaxRomBytes)
        {
            error = $"ROM file is too large (max 64 MB): {Path.GetFileName(fullPath)}";
            return false;
        }

        byte[] raw = File.ReadAllBytes(fullPath);
        string ext = Path.GetExtension(fullPath);

        if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
            return TryLoadZipBytes(raw, fullPath, out rom, out error);

        string displayName = Path.GetFileNameWithoutExtension(fullPath);
        return TryValidateBytes(raw, displayName, fullPath, out rom, out error);
    }

    public bool TryLoadZipBytes(
        byte[] zipBytes,
        string? sourcePath,
        [NotNullWhen(true)] out RombadilRom? rom,
        [NotNullWhen(false)] out string? error)
    {
        rom = null;

        if (!HasZipSignatures(zipBytes))
        {
            error = "File is not a valid ZIP archive.";
            return false;
        }

        using var stream = new MemoryStream(zipBytes, writable: false);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
        ZipArchiveEntry? match = null;
        int nesCount = 0;

        for (int i = 0; i < archive.Entries.Count; i++)
        {
            ZipArchiveEntry entry = archive.Entries[i];

            if (string.IsNullOrEmpty(entry.Name) || entry.FullName.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!entry.Name.EndsWith(".nes", StringComparison.OrdinalIgnoreCase))
                continue;

            nesCount++;
            match ??= entry;
        }

        if (nesCount == 0 || match == null)
        {
            error = "ZIP archive contains no .nes ROM file.";
            return false;
        }

        if (nesCount > 1)
        {
            error = $"ZIP archive contains {nesCount} .nes files; expected 1.";
            return false;
        }

        if (match.Length <= 0 || match.Length > MaxRomBytes)
        {
            error = $"ROM entry '{match.Name}' inside ZIP archive has an invalid size.";
            return false;
        }

        var romBytes = new byte[match.Length];
        using Stream entryStream = match.Open();
        entryStream.ReadExactly(romBytes);
        string displayName = Path.GetFileNameWithoutExtension(match.Name);
        return TryValidateBytes(romBytes, displayName, sourcePath, out rom, out error);
    }

    public bool TryValidateBytes(
        byte[] bytes,
        string displayName,
        string? sourcePath,
        [NotNullWhen(true)] out RombadilRom? rom,
        [NotNullWhen(false)] out string? error)
    {
        if (!NesMapperCatalog.TryValidateRom(bytes, out var header, out error))
        {
            rom = null;
            return false;
        }

        rom = RombadilRom.FromBytes(displayName, sourcePath, bytes, header);
        return true;
    }

    private static bool HasZipSignatures(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 22)
            return false;

        if (bytes[0] != (byte)'P' || bytes[1] != (byte)'K')
            return false;

        int searchStart = Math.Max(0, bytes.Length - 65557);

        for (int i = bytes.Length - 22; i >= searchStart; i--)
        {
            if (bytes[i] == (byte)'P' && bytes[i + 1] == (byte)'K' && bytes[i + 2] == 0x05 && bytes[i + 3] == 0x06)
                return true;
        }

        return false;
    }
}
