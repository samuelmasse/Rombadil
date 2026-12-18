RootLoop.Run<RootRombadilLoadState>(
    new GlfwOpenGLHost(),
    [new EngineShortcutsSetup(), new BridgeSetup()],
    injector =>
    {
        string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string romFile = Path.Combine(documentsPath, "Roms", "NES", "Legend of Zelda, The (USA) (Rev 1).nes");

        if (args.Length > 0)
            romFile = args[0];

        injector.Add(new RombadilStartupRom(File.ReadAllBytes(romFile)));
        injector.Add(new RombadilWindowOptions(true));
    });
