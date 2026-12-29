namespace Rombadil;

/// <summary>Root-scope startup launch options for Rombadil.</summary>
[Root]
public record RombadilLaunchConfig
{
    /// <summary>Gets an optional ROM file (.nes or .zip) to launch directly.</summary>
    [ConfigArgument("Optional ROM file (.nes or .zip) to launch directly.", Order = 0)]
    public string? Rom { get; init; }

    /// <summary>Gets whether to start on the Home screen without auto-loading a ROM.</summary>
    [ConfigOption("Start on the Home screen without auto-loading a ROM.")]
    public bool Home { get; init; }
}
