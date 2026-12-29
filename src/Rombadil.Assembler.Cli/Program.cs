var rootCommand = new RootCommand("Rombadil Assembler (rombadilasm)");
new ConfigBuilder()
    .WithEnvPrefix("ROMBADIL_ASM")
    .Add<AssemblerCliConfig>()
    .BindCommand(rootCommand, resolved => Run(resolved.Get<AssemblerCliConfig>()));

return rootCommand.Parse(args).Invoke();

static int Run(AssemblerCliConfig config)
{
    if (string.IsNullOrWhiteSpace(config.Input))
    {
        PrintError("input: ", "Input source file is required");
        return 1;
    }

    var input = new FileInfo(config.Input);

    if (!input.Exists)
    {
        PrintError($"{input.Name}: ", "File not found");
        return 1;
    }

    var segments = DefaultSegments();

    if (!string.IsNullOrWhiteSpace(config.Segments))
    {
        var segmentsFile = new FileInfo(config.Segments);

        if (!segmentsFile.Exists)
        {
            PrintError($"{segmentsFile.Name}: ", "Segments file not found");
            return 1;
        }

        try
        {
            segments = ParseSegments(File.ReadAllText(segmentsFile.FullName));
        }
        catch
        {
            PrintError($"{segmentsFile.Name}: ", "Failed to parse segments");
            return 1;
        }
    }

    var source = File.ReadAllLines(input.FullName);
    byte[] binary;

    try
    {
        binary = new Assembler6502(segments).Assemble(source);
    }
    catch (Assembler6502Exception e)
    {
        PrintError($"{input.Name}:{e.Line + 1}: ", e.Error.TrimEnd('.'));
        return 1;
    }

    var output = string.IsNullOrWhiteSpace(config.Output) ? null : new FileInfo(config.Output);
    var dir = Path.GetDirectoryName(input.FullName)!;
    var file = Path.Combine(dir, $"{Path.GetFileNameWithoutExtension(input.FullName)}.bin");

    if (output?.DirectoryName != null)
    {
        dir = output.DirectoryName;
        file = output.FullName;
    }

    Directory.CreateDirectory(dir);
    File.WriteAllBytes(file, binary);
    return 0;
}

static void PrintError(string context, string message)
{
    Console.Error.Write(context);
    Console.ForegroundColor = ConsoleColor.Red;
    Console.Error.Write("error: ");
    Console.ResetColor();
    Console.Error.WriteLine(message);
}

static List<AssemblerSegment> ParseSegments(string tomlContent)
{
    if (!Toml.TryToModel<TomlTable>(tomlContent, out var root, out _) || root.Count == 0)
        throw new InvalidDataException("Empty or invalid segments TOML.");

    var segments = new List<AssemblerSegment>();

    foreach (var (name, rawEntry) in root)
    {
        if (rawEntry is not TomlTable table)
            throw new InvalidDataException($"Segment '{name}' must be a TOML table.");

        var memoryStart = ReadInt(table, "MemoryStart", name);
        var fileSize = ReadInt(table, "FileSize", name);
        segments.Add(new AssemblerSegment(name, memoryStart, fileSize));
    }

    return segments;
}

static int ReadInt(TomlTable table, string key, string segmentName)
{
    if (!table.TryGetValue(key, out var raw))
        throw new InvalidDataException($"Segment '{segmentName}' is missing '{key}'.");

    if (raw is long i64 && i64 >= int.MinValue && i64 <= int.MaxValue)
        return (int)i64;

    if (raw is int i32)
        return i32;

    throw new InvalidDataException($"Segment '{segmentName}' key '{key}' must be an integer.");
}

static List<AssemblerSegment> DefaultSegments() =>
[
    new("Header", 0x0000, 0x0010),
    new("Code", 0x8000, 0x7FFA),
    new("Vectors", 0xFFFA, 0x0006),
    new("Chars", 0x0000, 0x2000),
];
