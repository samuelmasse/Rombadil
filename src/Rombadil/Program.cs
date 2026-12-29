return GameLauncher.RunRelease<RootRombadilLoadState>(
    new()
    {
        GameName = RombadilLaunchRegistration.GameName,
        EnvPrefix = RombadilLaunchRegistration.EnvPrefix,
        Description = RombadilLaunchRegistration.Description,
        CreateGraphicsHost = static () => new GlfwVulkanHost(),
        ConfigureConfig = RombadilLaunchRegistration.Configure,
        CreateSharedSetups = RombadilLaunchRegistration.CreateSharedSetups,
        ConfigureRoot = static root =>
        {
            var userPaths = root.Get<GameUserPaths>();
            var launch = root.Get<RombadilLaunchConfig>();
            var hasWindowConfig = File.Exists(userPaths.WindowConfigPath);
            var initialRomPath = launch.Home || string.IsNullOrWhiteSpace(launch.Rom) ? null : launch.Rom;
            root.Add(new RombadilAppOptions(userPaths, true, initialRomPath, !hasWindowConfig));
        },
    },
    args);
