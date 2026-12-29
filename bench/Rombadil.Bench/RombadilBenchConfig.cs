namespace Rombadil;

/// <summary>Environment-bound benchmark ROM directory configuration for <c>Rombadil.Bench</c>.</summary>
internal record RombadilBenchConfig
{
    /// <summary>Gets an optional directory containing local commercial NES ROMs to benchmark.</summary>
    [ConfigOption("Directory containing local NES ROM files for commercial benchmarks.")]
    public string? Roms { get; init; }
}
