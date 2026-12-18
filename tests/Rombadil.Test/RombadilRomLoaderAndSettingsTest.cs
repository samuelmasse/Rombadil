using AlvorKit;
using System.IO.Compression;

namespace Rombadil;

[TestClass]
public class RombadilRomLoaderAndSettingsTest
{
    private string tempDir = null!;

    [TestInitialize]
    public void Initialize()
    {
        tempDir = Path.Combine(Path.GetTempPath(), "Rombadil.Test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(tempDir))
            Directory.Delete(tempDir, recursive: true);
    }

    [TestMethod]
    public void RomLoader_LoadsValidNesAndSingleEntryZipAndRejectsInvalidArchives()
    {
        var loader = new RombadilRomLoader();
        byte[] validRom = CreateValidNrom();

        // Direct .nes file
        string nesPath = Path.Combine(tempDir, "DemoGame.nes");
        File.WriteAllBytes(nesPath, validRom);
        Assert.IsTrue(loader.TryLoadFromPath(nesPath, out var rom, out var err), err);
        Assert.AreEqual("DemoGame", rom.DisplayName);
        Assert.AreEqual(0, rom.Header.MapperNumber);

        // Single .nes inside .zip (with __MACOSX junk ignored)
        string zipPath = Path.Combine(tempDir, "Bundle.zip");
        CreateZip(zipPath, [("__MACOSX/._DemoGame.nes", [1, 2, 3]), ("DemoGame.nes", validRom)]);
        Assert.IsTrue(loader.TryLoadFromPath(zipPath, out var zipRom, out var zipErr), zipErr);
        Assert.AreEqual("DemoGame", zipRom.DisplayName);
        Assert.AreEqual(rom.Sha256Hex, zipRom.Sha256Hex);

        // ZIP with zero .nes entries
        string emptyZip = Path.Combine(tempDir, "NoRom.zip");
        CreateZip(emptyZip, [("readme.txt", [65, 66])]);
        Assert.IsFalse(loader.TryLoadFromPath(emptyZip, out _, out var noNesErr));
        StringAssert.Contains(noNesErr, "no .nes");

        // ZIP with multiple .nes entries -> explicit error, no silent fallback
        string multiZip = Path.Combine(tempDir, "Multi.zip");
        CreateZip(multiZip, [("A.nes", validRom), ("B.nes", validRom)]);
        Assert.IsFalse(loader.TryLoadFromPath(multiZip, out _, out var multiErr));
        StringAssert.Contains(multiErr, "2 .nes files");

        // Corrupt .zip bytes
        string corruptZip = Path.Combine(tempDir, "Corrupt.zip");
        File.WriteAllBytes(corruptZip, [0x01, 0x02, 0x03, 0x04]);
        Assert.IsFalse(loader.TryLoadFromPath(corruptZip, out _, out var corruptErr));
        StringAssert.Contains(corruptErr, "valid ZIP");
    }

    [TestMethod]
    public void Settings_PersistsAndReloadsAllPreferencesAndRecentRoms()
    {
        var paths = GameUserPaths.FromRoot(tempDir);
        var options = new RombadilAppOptions(paths, PersistSettings: true, InitialRomPath: null, ApplyDefaultWindowSize: false);
        var settings = new RombadilSettings(options);

        settings.MasterVolume = 65;
        settings.Muted = true;
        settings.OverscanCrop = true;
        settings.AspectMode = RombadilAspectMode.Square;
        settings.IntegerScaling = true;
        settings.Palette = NesPalettePreset.Sharp;
        settings.RegionMode = RombadilRegionMode.Pal;
        settings.ActiveSaveSlot = 4;

        for (int i = 0; i < 12; i++)
            settings.RecordRecentRom(Path.Combine(tempDir, $"Game{i}.nes"));

        var reloaded = new RombadilSettings(options);
        Assert.AreEqual(65, reloaded.MasterVolume);
        Assert.IsTrue(reloaded.Muted);
        Assert.AreEqual(0f, reloaded.EffectiveAudioGain);
        Assert.IsTrue(reloaded.OverscanCrop);
        Assert.AreEqual(RombadilAspectMode.Square, reloaded.AspectMode);
        Assert.IsTrue(reloaded.IntegerScaling);
        Assert.AreEqual(NesPalettePreset.Sharp, reloaded.Palette);
        Assert.AreEqual(RombadilRegionMode.Pal, reloaded.RegionMode);
        Assert.AreEqual(4, reloaded.ActiveSaveSlot);
        Assert.AreEqual(RombadilSettings.MaxRecentRoms, reloaded.RecentRoms.Count);
        StringAssert.EndsWith(reloaded.RecentRoms[0], "Game11.nes");
    }

    [TestMethod]
    public void StateStore_SavesLoadsDeletesAndReportsEmptySlots()
    {
        var paths = GameUserPaths.FromRoot(tempDir);
        var store = new RombadilStateStore(new(paths, true, null, false));
        const string hash = "deadbeef";

        Assert.IsFalse(store.GetSlotInfo(hash, 1).Exists);
        Assert.IsFalse(store.TryLoadSlot(hash, 1, out _, out var emptyErr));
        StringAssert.Contains(emptyErr, "empty");

        store.SaveSlot(hash, 2, [10, 20, 30]);
        var info = store.GetSlotInfo(hash, 2);
        Assert.IsTrue(info.Exists);
        Assert.IsNotNull(info.SavedLocalTime);
        Assert.IsTrue(store.TryLoadSlot(hash, 2, out var loaded, out _));
        CollectionAssert.AreEqual(new byte[] { 10, 20, 30 }, loaded);

        Assert.IsTrue(store.DeleteSlot(hash, 2));
        Assert.IsFalse(store.GetSlotInfo(hash, 2).Exists);
    }

    [TestMethod]
    public void LibraryFolders_PersistNavigateSubfoldersAndStepUpCleanly()
    {
        string sourceA = Path.Combine(tempDir, "NES");
        string subHacks = Path.Combine(sourceA, "Hacks");
        string sourceB = Path.Combine(tempDir, "Homebrew");
        Directory.CreateDirectory(subHacks);
        Directory.CreateDirectory(sourceB);
        File.WriteAllBytes(Path.Combine(sourceA, "Zelda.nes"), CreateValidNrom());
        File.WriteAllBytes(Path.Combine(sourceA, "Notes.txt"), [1, 2]);
        File.WriteAllBytes(Path.Combine(subHacks, "RomHack.zip"), [1, 2]);

        var paths = GameUserPaths.FromRoot(Path.Combine(tempDir, "cfg"));
        var options = new RombadilAppOptions(paths, PersistSettings: true, InitialRomPath: null, ApplyDefaultWindowSize: false);
        var settings = new RombadilSettings(options);

        Assert.IsTrue(settings.AddLibraryFolder(sourceA));
        Assert.IsFalse(settings.AddLibraryFolder(sourceA));
        Assert.IsTrue(settings.AddLibraryFolder(sourceB));

        var reloaded = new RombadilSettings(options);
        Assert.AreEqual(2, reloaded.LibraryFolders.Count);

        var entries = new List<RombadilLibraryEntry>();
        RombadilLibraryFs.ListDirectory(sourceA, true, entries);
        Assert.AreEqual(2, entries.Count);
        Assert.AreEqual(RombadilLibraryEntryKind.Folder, entries[0].Kind);
        Assert.AreEqual("Hacks", entries[0].Name);
        Assert.AreEqual(RombadilLibraryEntryKind.Rom, entries[1].Kind);
        Assert.AreEqual("Zelda", entries[1].Name);
        Assert.AreEqual("NES  ›  Hacks", RombadilLibraryFs.FormatBreadcrumb(sourceA, subHacks));

        var nav = new RombadilLibraryNavState(reloaded);
        nav.OpenLibrarySource(sourceA);
        nav.OpenLibrarySubfolder(subHacks);
        Assert.IsTrue(nav.TryStepLibraryUp());
        Assert.AreEqual(RombadilLibraryFs.NormalizeFolderPath(sourceA), nav.CurrentLibraryPath);
        Assert.IsTrue(nav.TryStepLibraryUp());
        Assert.IsNull(nav.CurrentLibraryPath);
        Assert.IsFalse(nav.TryStepLibraryUp());
    }

    private static byte[] CreateValidNrom()
    {
        var rom = new byte[0x4010];
        rom[0] = (byte)'N';
        rom[1] = (byte)'E';
        rom[2] = (byte)'S';
        rom[3] = 0x1A;
        rom[4] = 1;
        return rom;
    }

    private static void CreateZip(string path, (string Name, byte[] Data)[] entries)
    {
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

        foreach (var (name, data) in entries)
        {
            var entry = zip.CreateEntry(name);
            using var s = entry.Open();
            s.Write(data);
        }
    }
}
