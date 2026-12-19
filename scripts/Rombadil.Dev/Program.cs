var devUserPaths = GameUserPaths.FromRoot(Path.Combine(Path.GetTempPath(), "Rombadil.Dev"));
string? initialRomPath = null;

if (args.Length > 0)
{
    if (!string.Equals(args[0], "--home", StringComparison.OrdinalIgnoreCase))
        initialRomPath = args[0];
}
else
{
    string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    string defaultRom = Path.Combine(documentsPath, "Roms", "NES", "Legend of Zelda, The (USA) (Rev 1).nes");

    if (File.Exists(defaultRom))
        initialRomPath = defaultRom;
}

RootLoop.Run<RootRombadilLoadState>(
    new GlfwVulkanHost(),
    [
        new UiSetup(),
        RombadilControls.CreateEngineShortcutsSetup(),
        RombadilControls.CreatePerfOverlaySetup(),
        new BridgeSetup("Rombadil"),
    ],
    injector =>
    {
        injector.Add(new RombadilAppOptions(devUserPaths, false, initialRomPath, true));
    });
