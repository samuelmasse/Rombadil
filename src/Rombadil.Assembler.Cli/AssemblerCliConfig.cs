namespace Rombadil;

/// <summary>Command-line and configuration options for <c>rombadilasm</c>.</summary>
public record AssemblerCliConfig
{
    /// <summary>Gets the input 6502 assembly source file path.</summary>
    [ConfigArgument("Input source file", Order = 0)]
    public string? Input { get; init; }

    /// <summary>Gets the optional output binary file path.</summary>
    [ConfigOption("Output binary file", Alias = "-o")]
    public string? Output { get; init; }

    /// <summary>Gets the optional TOML segment map file path.</summary>
    [ConfigOption("Segment map TOML file", Alias = "-s")]
    public string? Segments { get; init; }
}
