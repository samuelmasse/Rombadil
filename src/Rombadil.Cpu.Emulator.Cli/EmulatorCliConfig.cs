namespace Rombadil;

/// <summary>Command-line and configuration options for <c>rombadil6502</c>.</summary>
public record EmulatorCliConfig
{
    /// <summary>Gets the input binary file path.</summary>
    [ConfigArgument("Input binary file", Order = 0)]
    public string? Input { get; init; }

    /// <summary>Gets the start offset of the program in the binary file (decimal, <c>0x</c>, <c>$</c>, or <c>h</c>).</summary>
    [ConfigOption("Start of the program in the binary file", Alias = "-s")]
    public string? Start { get; init; }

    /// <summary>Gets the length of the program in the binary file (decimal, <c>0x</c>, <c>$</c>, or <c>h</c>).</summary>
    [ConfigOption("Length of the program in the binary file", Alias = "-l")]
    public string? Length { get; init; }

    /// <summary>Gets the memory locations to load the program into.</summary>
    [ConfigOption("Memory location to write the program to", Alias = "-m")]
    public string[] MemoryLocation { get; init; } = [];

    /// <summary>Gets the optional initial program counter value.</summary>
    [ConfigOption("Initial value of the program counter", Alias = "-p")]
    public string? ProgramCounter { get; init; }

    /// <summary>Gets the memory region remap specifications (<c>source,length=target</c>).</summary>
    [ConfigOption("Remap memory region (source,length=target)", Alias = "-r")]
    public string[] Remap { get; init; } = [];

    /// <summary>Gets the byte write specifications (<c>start[,length]=value</c>) applied before execution.</summary>
    [ConfigOption("Write byte values to memory before starting execution (start,length=value)", Alias = "-b")]
    public string[] Byte { get; init; } = [];

    /// <summary>Gets the word write specifications (<c>start[,length]=value</c>) applied before execution.</summary>
    [ConfigOption("Write word values to memory before starting execution (start,length=value)", Alias = "-w")]
    public string[] Word { get; init; } = [];
}
