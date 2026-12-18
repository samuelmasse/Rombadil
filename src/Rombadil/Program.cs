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
        byte[] rom;
        try
        {
            rom = File.ReadAllBytes(args[0]);
        }
        catch
        {
            rom = new byte[0xFFFF];
            rom[4] = 1;
        }

        injector.Add(new RombadilStartupRom(rom));
        injector.Add(new RombadilWindowOptions(!hasWindowConfig));
    });
