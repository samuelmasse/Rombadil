namespace Rombadil;

public class NesEmulator
{
    public const double NtscCpuHz = 1789772.7272727273;
    public const double PalCpuHz = 1662607.0;
    public const long NtscCyclesPerFrame = 29781;
    public const long PalCyclesPerFrame = 33248;

    private const uint StateVersion = 1;
    private const int StateHeaderBytes = 76;

    private readonly NesRomHeader header;
    private readonly NesRegion region;
    private readonly byte[] romHash;
    private readonly CpuEmulatorState state;
    private readonly NesMapper mapper;
    private readonly NesPpu ppu;
    private readonly NesApu apu;
    private readonly NesController controller1;
    private readonly NesController controller2;
    private readonly NesMemoryBus bus;
    private readonly CpuEmulator6502 cpu;

    public NesRomHeader Header => header;
    public NesRegion Region => region;
    public double CpuHz => region == NesRegion.Pal ? PalCpuHz : NtscCpuHz;
    public long CyclesPerFrame => region == NesRegion.Pal ? PalCyclesPerFrame : NtscCyclesPerFrame;
    public int BatterySaveSize => mapper.BatterySaveSize;
    public bool BatterySaveDirty => mapper.BatterySaveDirty;

    public NesEmulator(Memory<byte> rom, Memory<byte> framebuffer, List<int> samples)
        : this(rom, framebuffer, samples, null) { }

    public NesEmulator(Memory<byte> rom, Memory<byte> framebuffer, List<int> samples, NesRegion? regionOverride)
    {
        if (!NesRomHeader.TryParse(rom.Span, out header, out var headerError))
            throw new InvalidDataException(headerError);

        if (!NesMapperCatalog.IsSupported(header.MapperNumber))
            throw new NotSupportedException(NesMapperCatalog.FormatUnsupportedMessage(header.MapperNumber));

        region = regionOverride ?? header.Region;
        romHash = SHA256.HashData(rom.Span);
        mapper = CreateMapper(rom, header);
        state = new CpuEmulatorState();
        ppu = new NesPpu(mapper, framebuffer, region);
        apu = new(mapper, samples, region);
        controller1 = new NesController();
        controller2 = new NesController();
        bus = new NesMemoryBus(state, mapper, ppu, apu, controller1, controller2);
        cpu = new CpuEmulator6502(state, bus);
        Reset();
    }

    public void Reset()
    {
        cpu.Reset();
        ppu.Reset();
        apu.Reset();
    }

    public void SetPalette(NesPalettePreset preset) => ppu.SetPalette(preset);

    public long Step(long cycles)
    {
        long target = state.Cycles + cycles;

        while (state.Cycles < target)
            StepBatch(target);

        SyncAll();
        return state.Cycles - target;
    }

    public void StepFrame()
    {
        while (!StepBatch(long.MaxValue)) { }
        SyncAll();
    }

    public byte PeekCpuMemory(ushort addr) => bus.Peek(addr);
    public void LoadBatterySave(ReadOnlySpan<byte> source) => mapper.LoadBatterySave(source);
    public void CopyBatterySave(Span<byte> destination) => mapper.CopyBatterySave(destination);
    public void MarkBatterySaveClean() => mapper.MarkBatterySaveClean();
    public void SetButtons1(NesButtons buttons) => controller1.SetButtons(buttons);
    public void SetButtons2(NesButtons buttons) => controller2.SetButtons(buttons);

    public byte[] SaveState()
    {
        SyncAll();
        byte[] payload = SerializePayload();
        byte[] payloadHash = SHA256.HashData(payload);
        var result = new byte[StateHeaderBytes + payload.Length];

        using var stream = new MemoryStream(result, writable: true);
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)'R');
        writer.Write((byte)'M');
        writer.Write((byte)'B');
        writer.Write((byte)'S');
        writer.Write(StateVersion);
        writer.Write((byte)region);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write(romHash);
        writer.Write(payloadHash);
        writer.Write(payload);
        return result;
    }

    public bool TryLoadState(ReadOnlySpan<byte> data, [NotNullWhen(false)] out string? error)
    {
        if (data.Length < StateHeaderBytes)
        {
            error = "Save state file is too small or corrupted.";
            return false;
        }

        if (data[0] != (byte)'R' || data[1] != (byte)'M' || data[2] != (byte)'B' || data[3] != (byte)'S')
        {
            error = "File is not a valid Rombadil save state.";
            return false;
        }

        uint version = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4));

        if (version != StateVersion)
        {
            error = $"Unsupported save state version {version} (expected {StateVersion}).";
            return false;
        }

        var savedRegion = (NesRegion)data[8];

        if (savedRegion != region)
        {
            string savedName = savedRegion.ToString().ToUpperInvariant();
            string currentName = region.ToString().ToUpperInvariant();
            error = $"Save state uses {savedName} timing; current timing is {currentName}.";
            return false;
        }

        if (!data.Slice(12, 32).SequenceEqual(romHash))
        {
            error = "Save state belongs to a different ROM.";
            return false;
        }

        ReadOnlySpan<byte> payload = data[StateHeaderBytes..];
        Span<byte> computedHash = stackalloc byte[32];
        SHA256.HashData(payload, computedHash);

        if (!data.Slice(44, 32).SequenceEqual(computedHash))
        {
            error = "Save state checksum mismatch (file is corrupted).";
            return false;
        }

        DeserializePayload(payload);
        error = null;
        return true;
    }

    private byte[] SerializePayload()
    {
        using var stream = new MemoryStream(16384);
        using var writer = new BinaryWriter(stream);
        writer.Write(state.PC);
        writer.Write(state.AC);
        writer.Write(state.X);
        writer.Write(state.Y);
        writer.Write((byte)state.SR);
        writer.Write(state.SP);
        writer.Write(state.Cycles);
        bus.SaveState(writer);
        ppu.SaveState(writer);
        apu.SaveState(writer);
        controller1.SaveState(writer);
        controller2.SaveState(writer);
        mapper.SaveState(writer);
        return stream.ToArray();
    }

    private void DeserializePayload(ReadOnlySpan<byte> payload)
    {
        using var stream = new MemoryStream(payload.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        state.PC = reader.ReadUInt16();
        state.AC = reader.ReadByte();
        state.X = reader.ReadByte();
        state.Y = reader.ReadByte();
        state.SR = (CpuStatus)reader.ReadByte();
        state.SP = reader.ReadByte();
        state.Cycles = reader.ReadInt64();
        bus.LoadState(reader);
        ppu.LoadState(reader);
        apu.LoadState(reader);
        controller1.LoadState(reader);
        controller2.LoadState(reader);
        mapper.LoadState(reader);
    }

    private void SyncAll()
    {
        while (apu.Cycles < state.Cycles)
        {
            apu.StepTo(state.Cycles);
            state.Cycles += apu.ConsumeDmcStallCycles();
        }

        if (ppu.Cycles < state.Cycles * 3)
            ppu.StepTo(state.Cycles * 3);
    }

    private bool StepBatch(long maxCycles)
    {
        bool irqMasked = state.Interrupt;
        long ppuHorizonCycles = (ppu.NextEventPpuCycle() + 2) / 3;
        long apuHorizonCycles = apu.NextCpuEventCycle(irqMasked);
        long horizon = Math.Min(maxCycles, Math.Min(ppuHorizonCycles, apuHorizonCycles));
        bus.SyncHorizon = horizon;

        do
        {
            bus.PpuSyncBaseCycles = state.Cycles;
            cpu.Step();
        }
        while (state.Cycles < bus.SyncHorizon && state.Interrupt == irqMasked);

        state.Cycles += apu.ConsumeDmcStallCycles();

        if (state.Cycles >= apuHorizonCycles || bus.SyncHorizon == 0 || !state.Interrupt)
        {
            while (apu.Cycles < state.Cycles)
            {
                apu.StepTo(state.Cycles);
                state.Cycles += apu.ConsumeDmcStallCycles();
            }
        }

        long preStepPpuTarget = bus.PpuSyncBaseCycles * 3;
        if (ppu.Cycles < preStepPpuTarget)
            ppu.StepTo(preStepPpuTarget);

        if (ppu.PendingNmi)
        {
            cpu.Nmi();
            ppu.ClearPendingNmi();
        }

        if (mapper.PendingIrq)
        {
            cpu.Irq();
            mapper.ClearPendingIrq();
        }

        if (apu.PendingIrq)
            cpu.Irq();

        long postStepPpuTarget = state.Cycles * 3;
        if (postStepPpuTarget >= ppu.NextEventPpuCycle() || bus.SyncHorizon == 0 || ppu.PendingNmi || mapper.PendingIrq)
            ppu.StepTo(postStepPpuTarget);

        return ppu.ConsumeFrameCompleted();
    }

    private static NesMapper CreateMapper(Memory<byte> rom, NesRomHeader header)
    {
        int prgStart = header.PrgStartOffset;
        var prg = rom.Slice(prgStart, header.PrgRomBytes);
        var chr = rom.Slice(prgStart + prg.Length, header.ChrRomBytes);
        var mirroring = header.FourScreen
            ? NesMirroring.FourScreen
            : header.VerticalMirroring ? NesMirroring.Vertical : NesMirroring.Horizontal;
        var ram = new NesCartridgeRamSizes(header.PrgRamSize, header.PrgNvRamSize, header.ChrRamSize, header.ChrNvRamSize);

        return header.MapperNumber switch
        {
            0 => new NesMapperNrom(prg, chr, mirroring, ram),
            1 => new NesMapperMmc1(prg, chr, ram),
            2 => new NesMapperUxrom(prg, chr, mirroring, header.Submapper == 2, ram),
            3 => new NesMapperCnrom(prg, chr, mirroring, ram),
            4 => CreateMmc3(prg, chr, header, ram),
            5 => new NesMapperMmc5(prg, chr, mirroring, ram),
            7 => new NesMapperAxrom(prg, chr, ram),
            9 => new NesMapperMmc2(prg, chr, mirroring, ram),
            10 => new NesMapperMmc4(prg, chr, mirroring, ram),
            11 => new NesMapperColorDreams(prg, chr, mirroring, ram),
            23 => new NesMapperVrc2Vrc4(prg, chr, mirroring, GetMapper23VrcRegisterMapping(header), ram),
            24 => new NesMapperVrc6(prg, chr, mirroring, false, ram),
            25 => new NesMapperVrc2Vrc4(prg, chr, mirroring, GetMapper25VrcRegisterMapping(header), ram),
            26 => new NesMapperVrc6(prg, chr, mirroring, true, ram),
            34 => new NesMapperBnromNina(prg, chr, mirroring, header.Submapper == 1 || chr.Length > 0x2000, ram),
            66 => new NesMapperGxrom(prg, chr, mirroring, ram),
            69 => new NesMapperFme7(prg, chr, mirroring, ram),
            71 => new NesMapperCamerica(prg, chr, mirroring, true, ram),
            148 => new NesMapper148(prg, chr, mirroring, ram),
            155 => new NesMapperMmc1(prg, chr, ram, true),
            _ => throw new NotSupportedException(NesMapperCatalog.FormatUnsupportedMessage(header.MapperNumber)),
        };
    }

    private static NesMapper CreateMmc3(Memory<byte> prg, Memory<byte> chr, NesRomHeader header, NesCartridgeRamSizes ram)
    {
        bool isMmc6 = header.Submapper == 1;

        if (isMmc6 && ram.PrgRam == 0 && ram.PrgNvRam == 0)
            ram = new(header.HasBattery ? 0 : 0x400, header.HasBattery ? 0x400 : 0, ram.ChrRam, ram.ChrNvRam);

        return new NesMapperMmc3(prg, chr, header.FourScreen, isMmc6, ram);
    }

    private static NesVrcRegisterMapping GetMapper23VrcRegisterMapping(NesRomHeader header) => header.Submapper switch
    {
        1 or 3 => NesVrcRegisterMapping.Mapper23Vrc2BOrVrc4F,
        2 => NesVrcRegisterMapping.Mapper23Vrc4E,
        _ => NesVrcRegisterMapping.Mapper23,
    };

    private static NesVrcRegisterMapping GetMapper25VrcRegisterMapping(NesRomHeader header) => header.Submapper switch
    {
        1 or 3 => NesVrcRegisterMapping.Mapper25Vrc2COrVrc4B,
        2 => NesVrcRegisterMapping.Mapper25Vrc4D,
        _ => NesVrcRegisterMapping.Mapper25,
    };
}
