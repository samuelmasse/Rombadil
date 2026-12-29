namespace Rombadil;

/// <summary>Shared configuration schema and setups for Rombadil Release and <c>.Dev</c> launchers.</summary>
public static class RombadilLaunchRegistration
{
    /// <summary>Canonical game name for <c>Documents/My Games/Rombadil</c>.</summary>
    public const string GameName = "Rombadil";

    /// <summary>Environment variable prefix for Rombadil configuration.</summary>
    public const string EnvPrefix = "ROMBADIL";

    /// <summary>CLI description shown in <c>--help</c>.</summary>
    public const string Description = "Cycle-accurate NES emulator implemented in C# on AlvorKit.";

    /// <summary>Registers all Rombadil configuration records on <paramref name="builder"/>.</summary>
    public static void Configure(ConfigBuilder builder) =>
        builder.Add<RombadilLaunchConfig>();

    /// <summary>Creates the shared root setups applied to both Release and <c>.Dev</c> launches.</summary>
    public static IRootSetup[] CreateSharedSetups(ConfigLoadResult config, GameUserPaths userPaths) =>
    [
        new UiSetup(),
        RombadilControls.CreateEngineShortcutsSetup(),
        RombadilControls.CreatePerfOverlaySetup(),
    ];
}
