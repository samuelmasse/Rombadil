var userPaths = new GameUserPaths("Rombadil");
var hasWindowConfig = File.Exists(userPaths.WindowConfigPath);
string? initialRomPath = args.Length > 0 ? args[0] : null;

RootLoop.Run<RootRombadilLoadState>(
    new GlfwVulkanHost(),
    [
        new UiSetup(),
        RombadilControls.CreateEngineShortcutsSetup(),
        RombadilControls.CreatePerfOverlaySetup(),
        new WindowConfigSetup(userPaths.WindowConfigPath),
        new InputConfigSetup(userPaths.ControlsConfigPath),
    ],
    injector =>
    {
        injector.Add(new RombadilAppOptions(userPaths, true, initialRomPath, !hasWindowConfig));
    });
