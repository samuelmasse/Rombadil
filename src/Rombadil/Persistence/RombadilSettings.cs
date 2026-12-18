namespace Rombadil;

/// <summary>Game-owned audio, video, emulation, and library preferences persisted to <c>Settings.toml</c>.</summary>
[Root]
public class RombadilSettings
{
    public const int MaxRecentRoms = 10;
    public const int SaveSlotCount = 5;

    private readonly RombadilSettingsStore store;
    private readonly List<string> libraryFolders = [];
    private readonly List<string> recentRoms = [];
    private int libraryRevision;
    private SettingsData data = new()
    {
        MasterVolume = 80,
        ActiveSaveSlot = 1,
    };

    public int MasterVolume
    {
        get => data.MasterVolume;
        set
        {
            int clamped = Math.Clamp(value, 0, 100);

            if (data.MasterVolume == clamped)
                return;

            data.MasterVolume = clamped;
            Save();
        }
    }

    public bool Muted
    {
        get => data.Muted;
        set
        {
            if (data.Muted == value)
                return;

            data.Muted = value;
            Save();
        }
    }

    public bool OverscanCrop
    {
        get => data.OverscanCrop;
        set
        {
            if (data.OverscanCrop == value)
                return;

            data.OverscanCrop = value;
            Save();
        }
    }

    public RombadilAspectMode AspectMode
    {
        get => data.AspectMode;
        set
        {
            if (data.AspectMode == value)
                return;

            data.AspectMode = value;
            Save();
        }
    }

    public bool IntegerScaling
    {
        get => data.IntegerScaling;
        set
        {
            if (data.IntegerScaling == value)
                return;

            data.IntegerScaling = value;
            Save();
        }
    }

    public NesPalettePreset Palette
    {
        get => data.Palette;
        set
        {
            if (data.Palette == value)
                return;

            data.Palette = value;
            Save();
        }
    }

    public RombadilRegionMode RegionMode
    {
        get => data.RegionMode;
        set
        {
            if (data.RegionMode == value)
                return;

            data.RegionMode = value;
            Save();
        }
    }

    public int ActiveSaveSlot
    {
        get => data.ActiveSaveSlot;
        set
        {
            int clamped = Math.Clamp(value, 1, SaveSlotCount);

            if (data.ActiveSaveSlot == clamped)
                return;

            data.ActiveSaveSlot = clamped;
            Save();
        }
    }

    public IReadOnlyList<string> LibraryFolders => libraryFolders;
    public int LibraryRevision => libraryRevision;
    public IReadOnlyList<string> RecentRoms => recentRoms;
    public float EffectiveAudioGain => data.Muted ? 0f : data.MasterVolume / 100f;

    public RombadilSettings(RombadilAppOptions options)
    {
        store = new(options.UserPaths.SettingsPath, options.PersistSettings);
        store.Load(ref data, libraryFolders, recentRoms);
    }

    public NesRegion ResolveRegion(NesRomHeader header) => data.RegionMode switch
    {
        RombadilRegionMode.Ntsc => NesRegion.Ntsc,
        RombadilRegionMode.Pal => NesRegion.Pal,
        _ => header.Region,
    };

    public bool AddLibraryFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            return false;

        string normalized = RombadilLibraryFs.NormalizeFolderPath(folderPath);

        for (int i = 0; i < libraryFolders.Count; i++)
        {
            if (string.Equals(libraryFolders[i], normalized, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        libraryFolders.Add(normalized);
        libraryRevision++;
        Save();
        return true;
    }

    public bool RemoveLibraryFolder(string folderPath)
    {
        var removed = false;

        for (int i = libraryFolders.Count - 1; i >= 0; i--)
        {
            if (string.Equals(libraryFolders[i], folderPath, StringComparison.OrdinalIgnoreCase))
            {
                libraryFolders.RemoveAt(i);
                removed = true;
            }
        }

        if (!removed)
            return false;

        libraryRevision++;
        Save();
        return true;
    }

    public void RecordRecentRom(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            return;

        string normalized = Path.GetFullPath(fullPath);

        for (int i = recentRoms.Count - 1; i >= 0; i--)
        {
            if (string.Equals(recentRoms[i], normalized, StringComparison.OrdinalIgnoreCase))
                recentRoms.RemoveAt(i);
        }

        recentRoms.Insert(0, normalized);

        while (recentRoms.Count > MaxRecentRoms)
            recentRoms.RemoveAt(recentRoms.Count - 1);

        Save();
    }

    public void RemoveRecentRom(string path)
    {
        for (int i = recentRoms.Count - 1; i >= 0; i--)
        {
            if (string.Equals(recentRoms[i], path, StringComparison.OrdinalIgnoreCase))
                recentRoms.RemoveAt(i);
        }

        Save();
    }

    public void ClearRecentRoms()
    {
        if (recentRoms.Count == 0)
            return;

        recentRoms.Clear();
        Save();
    }

    public void AdjustVolume(int delta)
    {
        if (data.Muted && delta > 0)
            data.Muted = false;

        MasterVolume = data.MasterVolume + delta;
    }

    public void ToggleMute() => Muted = !Muted;

    private void Save() => store.Save(in data, libraryFolders, recentRoms);

    public struct SettingsData
    {
        public int MasterVolume;
        public bool Muted;
        public bool OverscanCrop;
        public RombadilAspectMode AspectMode;
        public bool IntegerScaling;
        public NesPalettePreset Palette;
        public RombadilRegionMode RegionMode;
        public int ActiveSaveSlot;
    }
}
