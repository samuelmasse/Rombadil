namespace Rombadil;

internal readonly record struct RombadilInputBeat(int StartFrame, int EndFrame, NesButtons Buttons);

internal readonly record struct RombadilRomSpec(
    string Name,
    string FileName,
    string Description,
    int WarmupFrames,
    int MeasureFrames,
    RombadilInputBeat[] Script);

internal class RombadilBenchWorkload(
    string name,
    Func<byte[]> loadRom,
    int warmupFrames,
    int measureFrames,
    RombadilInputBeat[] script)
{
    private readonly byte[] framebuffer = new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4];
    private readonly List<int> samples = [];
    private NesEmulator? emulator;
    private byte[]? snapshot;
    private byte[]? expectedHash;

    public BenchResult Measure()
    {
        EnsurePrepared();

        if (!emulator!.TryLoadState(snapshot!, out var error))
            throw new InvalidOperationException($"Failed to restore benchmark snapshot for {name}: {error}");

        samples.Clear();
        long sampleTotal = 0;
        var timer = BenchTimer.Start();

        for (int i = 0; i < measureFrames; i++)
        {
            emulator.SetButtons1(ResolveButtons(warmupFrames + i));
            emulator.StepFrame();
            sampleTotal += samples.Count;
            samples.Clear();
        }

        var result = timer.Stop(measureFrames, "frame");
        VerifyDeterminism(sampleTotal);
        return result;
    }

    private void EnsurePrepared()
    {
        if (emulator != null)
            return;

        byte[] rom = loadRom();
        samples.EnsureCapacity(65536);
        emulator = new NesEmulator(rom, framebuffer, samples);

        for (int frame = 0; frame < warmupFrames; frame++)
        {
            emulator.SetButtons1(ResolveButtons(frame));
            emulator.StepFrame();
            samples.Clear();
        }

        emulator.SetButtons1(0);
        snapshot = emulator.SaveState();
    }

    private NesButtons ResolveButtons(int frame)
    {
        NesButtons buttons = 0;

        for (int i = 0; i < script.Length; i++)
        {
            var beat = script[i];

            if (frame >= beat.StartFrame && frame < beat.EndFrame)
                buttons |= beat.Buttons;
        }

        return buttons;
    }

    private void VerifyDeterminism(long sampleTotal)
    {
        Span<byte> countBytes = stackalloc byte[8];
        BitConverter.TryWriteBytes(countBytes, sampleTotal);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(framebuffer);
        hash.AppendData(countBytes);
        byte[] digest = hash.GetHashAndReset();

        if (expectedHash == null)
        {
            expectedHash = digest;

            if (ShouldPrintHashes())
                Console.Error.WriteLine($"[HASH] Rombadil/{name} = {Convert.ToHexString(digest)[..16]} samples={sampleTotal}");

            return;
        }

        if (!digest.AsSpan().SequenceEqual(expectedHash))
            throw new InvalidOperationException($"Non-deterministic output detected in benchmark '{name}'.");
    }

    private static bool ShouldPrintHashes()
    {
        var config = new ConfigBuilder()
            .WithEnvPrefix("BENCH")
            .Add<BenchHashConfig>()
            .Build([]);
        return config.ErrorMessage == null && config.Get<BenchHashConfig>().PrintHashes;
    }
}
