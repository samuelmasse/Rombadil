namespace Rombadil;

/// <summary>Loads and atomically persists <see cref="RombadilSettings"/> as PascalCase TOML.</summary>
public class RombadilSettingsStore(string path, bool persist)
{
    public void Load(ref RombadilSettings.SettingsData data, List<string> libraryFolders, List<string> recentRoms)
    {
        if (!persist || !File.Exists(path))
            return;

        string text = File.ReadAllText(path);

        if (!Toml.TryToModel(text, out TomlTable? root, out _))
            return;

        if (root == null)
            return;

        ReadAudio(root, ref data);
        ReadVideo(root, ref data);
        ReadLibrary(root, ref data, libraryFolders, recentRoms);
    }

    public void Save(in RombadilSettings.SettingsData data, IReadOnlyList<string> libraryFolders, IReadOnlyList<string> recentRoms)
    {
        if (!persist)
            return;

        string? directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        string toml = Serialize(in data, libraryFolders, recentRoms);
        string tempPath = path + ".tmp";
        File.WriteAllText(tempPath, toml, Encoding.UTF8);
        File.Move(tempPath, path, overwrite: true);
    }

    public static string Serialize(
        in RombadilSettings.SettingsData data,
        IReadOnlyList<string> libraryFolders,
        IReadOnlyList<string> recentRoms)
    {
        var audio = new TomlTable
        {
            ["MasterVolume"] = data.MasterVolume,
            ["Muted"] = data.Muted,
        };
        var video = new TomlTable
        {
            ["OverscanCrop"] = data.OverscanCrop,
            ["AspectMode"] = data.AspectMode.ToString(),
            ["IntegerScaling"] = data.IntegerScaling,
            ["Palette"] = data.Palette.ToString(),
            ["RegionMode"] = data.RegionMode.ToString(),
        };
        var folders = new TomlArray();

        for (int i = 0; i < libraryFolders.Count; i++)
            folders.Add(libraryFolders[i]);

        var recent = new TomlArray();

        for (int i = 0; i < recentRoms.Count; i++)
            recent.Add(recentRoms[i]);

        var library = new TomlTable
        {
            ["ActiveSaveSlot"] = data.ActiveSaveSlot,
            ["LibraryFolders"] = folders,
            ["RecentRoms"] = recent,
        };
        var root = new TomlTable
        {
            ["Audio"] = audio,
            ["Video"] = video,
            ["Library"] = library,
        };
        return Toml.FromModel(root);
    }

    private static void ReadAudio(TomlTable root, ref RombadilSettings.SettingsData data)
    {
        if (!TryGetTable(root, "Audio", out var table))
            return;

        if (TryGetInt(table, "MasterVolume", out int vol))
            data.MasterVolume = Math.Clamp(vol, 0, 100);

        if (TryGetBool(table, "Muted", out bool muted))
            data.Muted = muted;
    }

    private static void ReadVideo(TomlTable root, ref RombadilSettings.SettingsData data)
    {
        if (!TryGetTable(root, "Video", out var table))
            return;

        if (TryGetBool(table, "OverscanCrop", out bool crop))
            data.OverscanCrop = crop;

        if (TryGetEnum(table, "AspectMode", out RombadilAspectMode aspect))
            data.AspectMode = aspect;

        if (TryGetBool(table, "IntegerScaling", out bool integerScaling))
            data.IntegerScaling = integerScaling;

        if (TryGetEnum(table, "Palette", out NesPalettePreset palette))
            data.Palette = palette;

        if (TryGetEnum(table, "RegionMode", out RombadilRegionMode regionMode))
            data.RegionMode = regionMode;
    }

    private static void ReadLibrary(
        TomlTable root,
        ref RombadilSettings.SettingsData data,
        List<string> libraryFolders,
        List<string> recentRoms)
    {
        if (!TryGetTable(root, "Library", out var table))
            return;

        if (TryGetInt(table, "ActiveSaveSlot", out int slot))
            data.ActiveSaveSlot = Math.Clamp(slot, 1, RombadilSettings.SaveSlotCount);

        if (table.TryGetValue("LibraryFolders", out object? rawFolders) && rawFolders is TomlArray folderArray)
        {
            libraryFolders.Clear();

            for (int i = 0; i < folderArray.Count; i++)
            {
                if (folderArray[i] is string folder && !string.IsNullOrWhiteSpace(folder))
                    libraryFolders.Add(folder);
            }
        }

        if (!table.TryGetValue("RecentRoms", out object? raw) || raw is not TomlArray array)
            return;

        recentRoms.Clear();

        for (int i = 0; i < array.Count && recentRoms.Count < RombadilSettings.MaxRecentRoms; i++)
        {
            if (array[i] is string entry && !string.IsNullOrWhiteSpace(entry))
                recentRoms.Add(entry);
        }
    }

    private static bool TryGetTable(TomlTable root, string key, [NotNullWhen(true)] out TomlTable? table)
    {
        if (root.TryGetValue(key, out object? raw) && raw is TomlTable found)
        {
            table = found;
            return true;
        }

        table = null;
        return false;
    }

    private static bool TryGetInt(TomlTable table, string key, out int value)
    {
        if (table.TryGetValue(key, out object? raw) && raw is long longValue)
        {
            value = (int)Math.Clamp(longValue, int.MinValue, int.MaxValue);
            return true;
        }

        value = 0;
        return false;
    }

    private static bool TryGetBool(TomlTable table, string key, out bool value)
    {
        if (table.TryGetValue(key, out object? raw) && raw is bool boolValue)
        {
            value = boolValue;
            return true;
        }

        value = false;
        return false;
    }

    private static bool TryGetEnum<T>(TomlTable table, string key, out T value) where T : struct, Enum
    {
        if (table.TryGetValue(key, out object? raw) && raw is string text && Enum.TryParse(text, true, out value))
            return true;

        value = default;
        return false;
    }
}
