namespace Rombadil;

[Bench]
public class RombadilBenchmarks : IBenchSuiteProvider
{
    private const int DefaultMeasureFrames = 180;

    private static readonly RombadilRomSpec[] CommercialSpecs =
    [
        new("SuperMarioBros", "Super Mario Bros. (World).nes", "NROM (Mapper 0), World 1-1 active gameplay", 220, DefaultMeasureFrames,
        [
            new(60, 75, NesButtons.Start),
            new(190, 500, NesButtons.Right),
            new(240, 265, NesButtons.A),
            new(310, 335, NesButtons.A),
        ]),
        new(
            "SuperMarioBros3",
            "Super Mario Bros. 3 (USA) (Rev A).nes",
            "MMC3 (Mapper 4) scanline IRQ + scrolling gameplay",
            340,
            DefaultMeasureFrames,
        [
            new(90, 105, NesButtons.Start),
            new(150, 165, NesButtons.Start),
            new(210, 225, NesButtons.A),
            new(280, 600, NesButtons.Right),
            new(380, 405, NesButtons.A),
        ]),
        new("Castlevania", "Castlevania (USA).nes", "UxROM (Mapper 2), Stage 1 active gameplay", 280, DefaultMeasureFrames,
        [
            new(90, 105, NesButtons.Start),
            new(250, 500, NesButtons.Right),
            new(320, 335, NesButtons.B),
        ]),
        new(
            "Castlevania3",
            "Castlevania III - Dracula's Curse (USA).nes",
            "MMC5 (Mapper 5) extended PPU + IRQ + audio",
            420,
            DefaultMeasureFrames,
        [
            new(90, 105, NesButtons.Start),
            new(150, 165, NesButtons.Start),
            new(210, 225, NesButtons.Start),
            new(270, 285, NesButtons.Start),
            new(340, 650, NesButtons.Right),
        ]),
        new("Zelda", "Legend of Zelda, The (USA) (Rev 1).nes", "MMC1 (Mapper 1), overworld / attract gameplay", 300, DefaultMeasureFrames,
        [
            new(90, 105, NesButtons.Start),
            new(150, 165, NesButtons.Start),
            new(210, 225, NesButtons.Start),
            new(270, 380, NesButtons.Right),
            new(380, 500, NesButtons.Up),
        ]),
        new("Battletoads", "Battletoads (USA).nes", "AxROM (Mapper 7) tight PPU/CPU timing", 360, DefaultMeasureFrames,
        [
            new(120, 135, NesButtons.Start),
            new(200, 215, NesButtons.Start),
            new(320, 600, NesButtons.Right),
        ]),
        new("MegaMan2", "Mega Man 2 (USA).nes", "MMC1 (Mapper 1) scrolling + sprites + APU", 320, DefaultMeasureFrames,
        [
            new(100, 115, NesButtons.Start),
            new(160, 175, NesButtons.Start),
            new(220, 235, NesButtons.Start),
            new(290, 550, NesButtons.Right),
        ]),
    ];

    public BenchSuite Create()
    {
        var synthetic = BuildSyntheticGroup();
        var commercial = BuildCommercialGroup();
        BenchNode[] roots = commercial != null ? [synthetic, commercial] : [synthetic];
        return new("Rombadil.Bench", roots);
    }

    private static BenchNode BuildSyntheticGroup()
    {
        var cpu = new RombadilBenchWorkload("Synthetic/CpuLoop", RombadilSyntheticRoms.BuildCpuLoopRom, 10, DefaultMeasureFrames, []);
        var ppu = new RombadilBenchWorkload("Synthetic/PpuApu", RombadilSyntheticRoms.BuildPpuApuStressRom, 20, DefaultMeasureFrames, []);
        return BenchNode.Group("Synthetic", "Checked-in deterministic NES workloads (180 frames/sample)",
        [
            BenchNode.Measure("CpuLoop", "6502 ALU, indexed, and subroutine inner loop (rendering off)", cpu.Measure),
            BenchNode.Measure("PpuApu", "Full scrolling BG, 64 moving sprites, OAM DMA, and 4 APU channels", ppu.Measure),
        ]);
    }

    private static BenchNode? BuildCommercialGroup()
    {
        string? romDir = ResolveRomDirectory();

        if (romDir == null)
            return null;

        List<BenchNode> nodes = [];

        for (int i = 0; i < CommercialSpecs.Length; i++)
        {
            var spec = CommercialSpecs[i];
            string path = Path.Combine(romDir, spec.FileName);

            if (!File.Exists(path))
                continue;

            var workload = new RombadilBenchWorkload(
                $"Commercial/{spec.Name}",
                () => File.ReadAllBytes(path),
                spec.WarmupFrames,
                spec.MeasureFrames,
                spec.Script);
            nodes.Add(BenchNode.Measure(spec.Name, spec.Description, workload.Measure));
        }

        string groupDesc = $"Local NES ROM gameplay snapshots from {romDir} ({DefaultMeasureFrames} frames/sample)";
        return nodes.Count == 0 ? null : BenchNode.Group("Commercial", groupDesc, [.. nodes]);
    }

    private static string? ResolveRomDirectory()
    {
        var config = new ConfigBuilder()
            .WithEnvPrefix("ROMBADIL_BENCH")
            .Add<RombadilBenchConfig>()
            .Build([]);
        string? overrideDir = config.ErrorMessage == null ? config.Get<RombadilBenchConfig>().Roms : null;

        if (!string.IsNullOrWhiteSpace(overrideDir) && Directory.Exists(overrideDir))
            return overrideDir;

        string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Roms", "NES");
        return Directory.Exists(defaultDir) ? defaultDir : null;
    }
}
