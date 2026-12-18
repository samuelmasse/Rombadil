namespace Rombadil;

[TestClass]
public class NesMmc3A12Test
{
    [TestMethod]
    public void Mmc3_ZeroLatchReloadFiresIrqOnNextA12RisingEdge()
    {
        var mmc3 = new NesMapperMmc3(new byte[0x8000], new byte[0x2000], false, default);
        mmc3.Write(0xC000, 0); // Latch = 0
        mmc3.Write(0xC001, 0); // Reload flag
        mmc3.Write(0xE001, 0); // Enable IRQ

        Assert.IsFalse(mmc3.PendingIrq);

        // Low for >= 12 dots, then rising edge on A12.
        mmc3.NotifyPpuAddress(0x0000, 0);
        mmc3.NotifyPpuAddress(0x1000, 20);

        Assert.IsTrue(mmc3.PendingIrq);
    }

    [TestMethod]
    public void Mmc3_FiltersShortA12GlitchesAndCountsDistinctEdges()
    {
        var mmc3 = new NesMapperMmc3(new byte[0x8000], new byte[0x2000], false, default);
        mmc3.Write(0xC000, 2); // Latch = 2
        mmc3.Write(0xC001, 0); // Reload
        mmc3.Write(0xE001, 0); // Enable

        // Rising edge 1 -> reloads counter to 2.
        mmc3.NotifyPpuAddress(0x0000, 0);
        mmc3.NotifyPpuAddress(0x1000, 20);
        Assert.IsFalse(mmc3.PendingIrq);

        // Short 6-dot low gap (like consecutive sprite tiles) must be filtered out!
        mmc3.NotifyPpuAddress(0x2000, 22);
        mmc3.NotifyPpuAddress(0x1000, 26);
        Assert.IsFalse(mmc3.PendingIrq);

        // Rising edge 2 -> decrements 2 -> 1.
        mmc3.NotifyPpuAddress(0x0000, 30);
        mmc3.NotifyPpuAddress(0x1000, 50);
        Assert.IsFalse(mmc3.PendingIrq);

        // Rising edge 3 -> decrements 1 -> 0 -> asserts IRQ!
        mmc3.NotifyPpuAddress(0x0000, 60);
        mmc3.NotifyPpuAddress(0x1000, 80);
        Assert.IsTrue(mmc3.PendingIrq);
    }

    [TestMethod]
    public void Mmc3_PpuA12ClocksOncePerScanlineInBothBgAndSpritePatternModes()
    {
        // BG=$0000 / Sprites=$1000: 240 visible + 1 pre-render = 241 clocks per steady-state frame.
        Assert.AreEqual(241, CountA12IrqClocksInSteadyStateFrame(bgAt1000: false));
        // BG=$1000 / Sprites=$0000: 240 visible + pre-render dot 5 (after VBlank) + pre-render dot 325 = 242 clocks.
        Assert.AreEqual(242, CountA12IrqClocksInSteadyStateFrame(bgAt1000: true));
    }

    [TestMethod]
    public void Mmc6_Submapper1EnforcesIndependentHalfKbRamProtection()
    {
        var ram = new NesCartridgeRamSizes(0, 0x400, 0, 0);
        var mmc6 = new NesMapperMmc3(new byte[0x8000], new byte[0x2000], false, isMmc6: true, ram);

        // Disabled by default until $8000 bit 5 is set.
        mmc6.WritePrgRam(0x7000, 0x11);
        Assert.AreEqual((byte)0x00, mmc6.ReadPrgRam(0x7000));

        // Enable master PRG RAM via $8000 bit 5, enable low half R+W ($30), keep high half disabled.
        mmc6.Write(0x8000, 0x20);
        mmc6.Write(0xA001, 0x30);
        mmc6.WritePrgRam(0x7005, 0x42);
        mmc6.WritePrgRam(0x7205, 0x99); // High half disabled -> ignored

        Assert.AreEqual((byte)0x42, mmc6.ReadPrgRam(0x7005));
        Assert.AreEqual((byte)0x42, mmc6.ReadPrgRam(0x7405)); // Mirrored across $7000-$7FFF
        Assert.AreEqual((byte)0x00, mmc6.ReadPrgRam(0x7205));
        Assert.AreEqual((byte)0x00, mmc6.ReadPrgRam(0x6000)); // $6000-$6FFF open bus

        // Enable high half R+W ($C0), make low half read-only ($20).
        mmc6.Write(0xA001, 0xE0);
        mmc6.WritePrgRam(0x7005, 0x77); // Low half write-protected
        mmc6.WritePrgRam(0x7205, 0x88); // High half writable

        Assert.AreEqual((byte)0x42, mmc6.ReadPrgRam(0x7005));
        Assert.AreEqual((byte)0x88, mmc6.ReadPrgRam(0x7205));
    }

    private static int CountA12IrqClocksInSteadyStateFrame(bool bgAt1000)
    {
        var mmc3 = new NesMapperMmc3(new byte[0x8000], new byte[0x2000], false, default);
        var ppu = new NesPpu(mmc3, new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4]);
        ppu.Reset();

        // Latch = 0 -> every single filtered A12 rising edge raises PendingIrq.
        mmc3.Write(0xC000, 0);
        mmc3.Write(0xC001, 0);
        mmc3.Write(0xE001, 0);

        // Configure BG=$0000/Sprites=$1000 or BG=$1000/Sprites=$0000 and enable rendering.
        ppu.WriteRegister(0x2000, bgAt1000 ? (byte)0x10 : (byte)0x08);
        ppu.WriteRegister(0x2001, 0x18);

        // Warm up 1 frame so pre-render prefetch establishes steady-state wrap behavior.
        while (!ppu.Step())
            mmc3.ClearPendingIrq();

        mmc3.ClearPendingIrq();
        int clocks = 0;

        while (!ppu.Step())
        {
            if (mmc3.PendingIrq)
            {
                clocks++;
                mmc3.ClearPendingIrq();
            }
        }

        return clocks;
    }
}
