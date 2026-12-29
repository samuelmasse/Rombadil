return GameLauncher.RunDev<RootRombadilLoadState>(
    new()
    {
        GameName = RombadilLaunchRegistration.GameName,
        EnvPrefix = RombadilLaunchRegistration.EnvPrefix,
        Description = RombadilLaunchRegistration.Description,
        CreateGraphicsHost = static () => new GlfwVulkanHost(),
        ConfigureConfig = static builder =>
        {
            RombadilLaunchRegistration.Configure(builder);
            builder.Add<RombadilDevLaunchConfig>();
        },
        CreateSharedSetups = RombadilLaunchRegistration.CreateSharedSetups,
        ConfigureRoot = static root =>
        {
            var devUserPaths = GameUserPaths.FromRoot(Path.Combine(Path.GetTempPath(), "Rombadil.Dev"));
            var launch = root.Get<RombadilLaunchConfig>();
            var devLaunch = root.Get<RombadilDevLaunchConfig>();
            var initialRomPath = ResolveDevRomPath(launch, devLaunch);
            root.Add(new RombadilAppOptions(devUserPaths, false, initialRomPath, true));
        },
    },
    args,
    new BridgeSetup("Rombadil"));

static string? ResolveDevRomPath(RombadilLaunchConfig launch, RombadilDevLaunchConfig devLaunch)
{
    if (launch.Home)
        return null;

    if (!string.IsNullOrWhiteSpace(launch.Rom))
        return launch.Rom;

    if (!string.IsNullOrWhiteSpace(devLaunch.DevDefaultRom))
        return devLaunch.DevDefaultRom;

    var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    var defaultRom = Path.Combine(documentsPath, "Roms", "NES", "Legend of Zelda, The (USA) (Rev 1).nes");
    return File.Exists(defaultRom) ? defaultRom : null;
}
