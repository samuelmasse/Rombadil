namespace Rombadil;

/// <summary>Persists multi-slot emulator save states under <c>Documents/My Games/Rombadil/States/</c>.</summary>
[Root]
public class RombadilStateStore(RombadilAppOptions options)
{
    private readonly string statesDirectory = options.UserPaths.Resolve("States");

    public string GetSlotPath(string romHash, int slot) =>
        Path.Combine(statesDirectory, $"{romHash}.slot{slot}.state");

    public RombadilStateSlotInfo GetSlotInfo(string romHash, int slot)
    {
        string path = GetSlotPath(romHash, slot);

        if (!File.Exists(path))
            return new(slot, false, null);

        return new(slot, true, File.GetLastWriteTime(path));
    }

    public void SaveSlot(string romHash, int slot, ReadOnlySpan<byte> data)
    {
        Directory.CreateDirectory(statesDirectory);
        string path = GetSlotPath(romHash, slot);
        string tempPath = path + ".tmp";

        using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(data);
            stream.Flush(flushToDisk: true);
        }

        File.Move(tempPath, path, overwrite: true);
    }

    public bool TryLoadSlot(string romHash, int slot, [NotNullWhen(true)] out byte[]? data, [NotNullWhen(false)] out string? error)
    {
        string path = GetSlotPath(romHash, slot);

        if (!File.Exists(path))
        {
            data = null;
            error = $"Slot {slot} is empty.";
            return false;
        }

        data = File.ReadAllBytes(path);
        error = null;
        return true;
    }

    public bool DeleteSlot(string romHash, int slot)
    {
        string path = GetSlotPath(romHash, slot);

        if (!File.Exists(path))
            return false;

        File.Delete(path);
        return true;
    }
}
