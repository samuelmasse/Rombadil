var rootCommand = new RootCommand("Rombadil CPU Emulator (rombadil6502)");
new ConfigBuilder()
    .WithEnvPrefix("ROMBADIL_6502")
    .Add<EmulatorCliConfig>()
    .BindCommand(rootCommand, resolved => Run(resolved.Get<EmulatorCliConfig>()));

return rootCommand.Parse(args).Invoke();

static int Run(EmulatorCliConfig config)
{
    if (string.IsNullOrWhiteSpace(config.Input))
    {
        PrintError("input: ", "Input binary file is required");
        return 1;
    }

    var input = new FileInfo(config.Input);

    if (!input.Exists)
    {
        PrintError($"{input.Name}: ", "File not found");
        return 1;
    }

    if (!TryParseOptionalNumber(config.Start, "--start", out var start))
        return 1;

    if (!TryParseOptionalNumber(config.Length, "--length", out var length))
        return 1;

    ushort? pc = null;

    if (!string.IsNullOrWhiteSpace(config.ProgramCounter))
    {
        if (!TryParseNumber(config.ProgramCounter, "--program-counter", out var parsedPc))
            return 1;

        pc = parsedPc;
    }

    if (!TryParseNumberList(config.MemoryLocation, "--memory-location", out var mem))
        return 1;

    if (!TryParseRemaps(config.Remap, out var remap))
        return 1;

    if (!TryParseWrites(config.Byte, "byte", out var byteValues))
        return 1;

    if (!TryParseWrites(config.Word, "word", out var wordValues))
        return 1;

    var rom = File.ReadAllBytes(input.FullName);

    if (start >= rom.Length)
    {
        PrintError("start ", $"Out of range ({start} is larger than the file size of {rom.Length})");
        return 1;
    }

    if (length == 0)
        length = (ushort)(rom.Length - start);

    if (start + length > rom.Length)
    {
        PrintError("length ", $"Out of range ({start}+{length}={start + length} is larger than the file size of {rom.Length})");
        return 1;
    }

    var bytes = new byte[0x10000];

    if (mem.Count == 0)
        mem = [0];

    var prg = rom.AsSpan().Slice(start, length);

    foreach (var m in mem)
    {
        if (m + length > bytes.Length)
        {
            PrintError("memory ", $"Out of range ({m}+{length}={m + length} is larger than the memory available {bytes.Length})");
            return 1;
        }

        prg.CopyTo(bytes.AsSpan().Slice(m, length));
    }

    var map = new ushort[bytes.Length];

    for (var i = 0; i < map.Length; i++)
        map[i] = (ushort)i;

    foreach (var r in remap)
    {
        if (r.SourceStart + r.Length > bytes.Length)
        {
            PrintError("remap ",
                $"Out of range ({r.SourceStart}+{r.Length}={r.SourceStart + r.Length} is larger than the memory available {bytes.Length})");
            return 1;
        }

        if (r.TargetStart + r.Length > bytes.Length)
        {
            PrintError("remap ",
                $"Out of range ({r.TargetStart}+{r.Length}={r.TargetStart + r.Length} is larger than the memory available {bytes.Length})");
            return 1;
        }

        for (var i = 0; i < r.Length; i++)
            map[r.SourceStart + i] = (ushort)(r.TargetStart + i);
    }

    var state = new CpuEmulatorState();
    var bus = new CpuEmulatorBusMap(bytes, map);
    var cpu = new CpuEmulator6502(state, bus);
    var trace = new CpuInstructionTraceFormatter(state, bus, cpu);

    foreach (var value in byteValues)
    {
        if (value.Start + value.Length > bytes.Length)
        {
            PrintError("byte ",
                $"Out of range ({value.Start}+{value.Length}={value.Start + value.Length} " +
                $"is larger than the memory available {bytes.Length})");
            return 1;
        }

        if (value.Value > 0xFF)
        {
            PrintError("byte ", $"Invalid value {value.Value} cannot be higher than 255");
            return 1;
        }

        for (var i = 0; i < value.Length; i++)
            bus[(ushort)(value.Start + i)] = (byte)value.Value;
    }

    foreach (var value in wordValues)
    {
        var byteLength = value.Length * 2;

        if (value.Start + byteLength > bytes.Length)
        {
            PrintError("word ",
                $"Out of range ({value.Start}+{byteLength}={value.Start + byteLength} " +
                $"is larger than the memory available {bytes.Length})");
            return 1;
        }

        for (var i = 0; i < value.Length; i++)
        {
            bus[(ushort)(value.Start + i * 2)] = (byte)(value.Value & 0xFF);
            bus[(ushort)(value.Start + i * 2 + 1)] = (byte)((value.Value >> 8) & 0xFF);
        }
    }

    if (pc.HasValue)
        cpu.Reset(pc.Value);
    else cpu.Reset();

    CpuOpcode code;

    do
    {
        Console.WriteLine(trace.Format());
        code = (CpuOpcode)bus[state.PC];
        cpu.Step();
    }
    while (code != CpuOpcode.BRK);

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

static bool TryParseOptionalNumber(string? raw, string optionName, out ushort value)
{
    if (string.IsNullOrWhiteSpace(raw))
    {
        value = 0;
        return true;
    }

    return TryParseNumber(raw, optionName, out value);
}

static bool TryParseNumberList(string[] tokens, string optionName, out List<ushort> values)
{
    values = [];

    foreach (var token in tokens)
    {
        if (!TryParseNumber(token, optionName, out var parsed))
            return false;

        values.Add(parsed);
    }

    return true;
}

static bool TryParseRemaps(string[] tokens, out List<MemoryRegionRemap> remaps)
{
    remaps = [];

    foreach (var token in tokens)
    {
        try
        {
            var parts = token.Split('=');

            if (parts.Length != 2)
                throw new FormatException();

            var sourceParts = parts[0].Split(',');

            if (sourceParts.Length != 2)
                throw new FormatException();

            var source = ParseNumberString(sourceParts[0].Trim());
            var length = ParseNumberString(sourceParts[1].Trim());
            var target = ParseNumberString(parts[1].Trim());
            remaps.Add(new MemoryRegionRemap(source, target, length));
        }
        catch
        {
            PrintError("remap: ", $"Invalid remap '{token}'");
            return false;
        }
    }

    return true;
}

static bool TryParseWrites(string[] tokens, string type, out List<MemoryRegionWrite> writes)
{
    writes = [];

    foreach (var token in tokens)
    {
        try
        {
            var parts = token.Split('=');

            if (parts.Length != 2)
                throw new FormatException();

            var sourceParts = parts[0].Split(',');

            if (sourceParts.Length is 0 or > 2)
                throw new FormatException();

            var start = ParseNumberString(sourceParts[0].Trim());
            var length = sourceParts.Length > 1 ? ParseNumberString(sourceParts[1].Trim()) : (ushort)1;
            var value = ParseNumberString(parts[1].Trim());
            writes.Add(new MemoryRegionWrite(start, value, length));
        }
        catch
        {
            PrintError($"{type}: ", $"Invalid {type} '{token}'");
            return false;
        }
    }

    return true;
}

static bool TryParseNumber(string input, string optionName, out ushort value)
{
    try
    {
        value = ParseNumberString(input.Trim());
        return true;
    }
    catch
    {
        value = 0;
        PrintError($"{optionName}: ", $"Cannot parse argument '{input}' as expected 'System.UInt16'.");
        return false;
    }
}

static ushort ParseNumberString(string input)
{
    if (input.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        return Convert.ToUInt16(input[2..], 16);

    if (input.EndsWith('h') || input.EndsWith('H'))
        return Convert.ToUInt16(input[..^1], 16);

    if (input.StartsWith('$'))
        return Convert.ToUInt16(input[1..], 16);

    return Convert.ToUInt16(input, 10);
}
