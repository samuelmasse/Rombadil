var userPaths = new GameUserPaths("Rombadil");
var hasWindowConfig = File.Exists(userPaths.WindowConfigPath);

RootLoop.Run<RootRombadilLoadState>(
    new GlfwOpenGLHost(),
    [
        new EngineShortcutsSetup(),
        new WindowConfigSetup(userPaths.WindowConfigPath),
        new InputConfigSetup(userPaths.ControlsConfigPath),
    ],
    injector =>
    {
        byte[]? rom = args.Length > 0 && File.Exists(args[0]) ? File.ReadAllBytes(args[0]) : null;
        injector.Add(new RombadilStartupRom(rom));
        injector.Add(new RombadilWindowOptions(!hasWindowConfig));
    });
