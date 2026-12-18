namespace Rombadil;

[TestClass]
public class NesCoreFixesTest
{
    [TestMethod]
    public void InternalRam_Mirrors2KbAcross0000To1FFF()
    {
        byte[] rom = CreateNrom(
        [
            0xA9, 0x5A,             // LDA #$5A
            0x8D, 0x34, 0x09,       // STA $0934  (mirror of $0134)
            0xAD, 0x34, 0x19,       // LDA $1934  (mirror of $0134)
            0x8D, 0x00, 0x00,       // STA $0000
            0xA9, 0xA5,             // LDA #$A5
            0x8D, 0xFF, 0x1F,       // STA $1FFF  (mirror of $07FF)
            0xAD, 0xFF, 0x07,       // LDA $07FF
            0x8D, 0x01, 0x00,       // STA $0001
            0x8D, 0x18, 0x40,       // STA $4018  (CPU test reg ignored)
            0xAD, 0x18, 0x40,       // LDA $4018  (reads 0)
            0x8D, 0x02, 0x00,       // STA $0002
            0x4C, 0x1C, 0x80,       // JMP self
        ]);

        var emu = CreateEmulator(rom);
        emu.Step(80);

        Assert.AreEqual((byte)0x5A, emu.PeekCpuMemory(0x0134));
        Assert.AreEqual((byte)0x5A, emu.PeekCpuMemory(0x0934));
        Assert.AreEqual((byte)0x5A, emu.PeekCpuMemory(0x1134));
        Assert.AreEqual((byte)0x5A, emu.PeekCpuMemory(0x1934));
        Assert.AreEqual((byte)0x5A, emu.PeekCpuMemory(0x0000));
        Assert.AreEqual((byte)0xA5, emu.PeekCpuMemory(0x07FF));
        Assert.AreEqual((byte)0xA5, emu.PeekCpuMemory(0x1FFF));
        Assert.AreEqual((byte)0xA5, emu.PeekCpuMemory(0x0001));
        Assert.AreEqual((byte)0x00, emu.PeekCpuMemory(0x0002));
    }

    [TestMethod]
    public void Dmc_SampleAddressWrapsFromFFFFTo8000AndAppliesCpuStall()
    {
        var prg = new byte[0x8000];
        prg[0x7FFF] = 0xFF; // $FFFF
        prg[0x0000] = 0xAA; // $8000 (wrapped target)
        var mapper = new NesMapperNrom(prg, new byte[0x2000], NesMirroring.Horizontal, default);
        var dmc = new NesApuDmc(mapper);

        dmc.WriteRegister(0, 0x0F); // Fastest rate (54 cycles)
        dmc.WriteRegister(1, 0x40); // Initial level 64
        dmc.WriteRegister(2, 0xFF); // $C000 + ($FF << 6) = $FFC0
        dmc.WriteRegister(3, 0x05); // Length = 5 * 16 + 1 = 81 bytes (crosses $FFFF -> $8000!)
        dmc.Toggle(true);

        int totalStalls = dmc.ConsumeStallCycles();
        Assert.AreEqual(4, totalStalls);

        // Advance enough CPU cycles to fetch > 64 bytes and wrap past $FFFF into $8000 without throwing.
        for (int i = 0; i < 40000; i++)
        {
            dmc.Step();
            totalStalls += dmc.ConsumeStallCycles();
        }

        Assert.IsTrue(totalStalls >= 4 * 65);
    }

    [TestMethod]
    public void Pulse_ContinuousSweepOverflowMutingAndNegateQuirkWork()
    {
        // Period >= $400 with negate=0 and shift=0 has target = period * 2 >= $800 -> muted immediately even with sweep off.
        var pulse1 = new NesApuPulse(false);
        pulse1.Toggle(true);
        pulse1.WriteRegister(0, 0b1011_1111, false); // Duty 2, constant volume 15
        pulse1.WriteRegister(1, 0b0000_0000, false); // Sweep disabled, negate=0, shift=0
        pulse1.WriteRegister(2, 0x00, false);
        pulse1.WriteRegister(3, 0b0000_1100, false); // timerPeriod = $400 (1024), non-zero length
        StepDutyToHigh(pulse1);
        Assert.AreEqual(0f, pulse1.Sample());

        // Lower period ($200) -> target = $400 <= $7FF -> audible.
        pulse1.WriteRegister(3, 0b0000_1010, false); // timerPeriod = $200 (512)
        StepDutyToHigh(pulse1);
        Assert.AreEqual(15f, pulse1.Sample());

        // Verify Pulse 1 vs Pulse 2 negate quirk:
        // Period = 100, shift = 2 -> delta = 25.
        // Pulse 1 (one's complement): 100 - 25 - 1 = 74.
        // Pulse 2 (two's complement): 100 - 25 = 75.
        var p1 = new NesApuPulse(false);
        var p2 = new NesApuPulse(true);
        ConfigureSweepDown(p1, 100, 2);
        ConfigureSweepDown(p2, 100, 2);

        // Initial sweepDivider is 0, so one ClockSweep applies the sweep immediately.
        p1.ClockSweep();
        p2.ClockSweep();

        // Measure period by counting Step() cycles between duty transitions.
        int measuredP1 = MeasurePulsePeriod(p1);
        int measuredP2 = MeasurePulsePeriod(p2);
        Assert.AreEqual(74, measuredP1);
        Assert.AreEqual(75, measuredP2);
    }

    [TestMethod]
    public void RomHeader_ValidatesMagicLengthNes20SizesAndUnsupportedMappers()
    {
        Assert.IsFalse(NesRomHeader.TryParse(new byte[10], out _, out var shortErr));
        StringAssert.Contains(shortErr, "too small");

        var badMagic = new byte[0x4010];
        badMagic[4] = 1;
        Assert.IsFalse(NesRomHeader.TryParse(badMagic, out _, out var magicErr));
        StringAssert.Contains(magicErr, "signature");

        var zeroPrg = new byte[0x10];
        zeroPrg[0] = (byte)'N';
        zeroPrg[1] = (byte)'E';
        zeroPrg[2] = (byte)'S';
        zeroPrg[3] = 0x1A;
        Assert.IsFalse(NesRomHeader.TryParse(zeroPrg, out _, out var prgErr));
        StringAssert.Contains(prgErr, "PRG ROM");

        var truncated = new byte[0x2010];
        truncated[0] = (byte)'N';
        truncated[1] = (byte)'E';
        truncated[2] = (byte)'S';
        truncated[3] = 0x1A;
        truncated[4] = 1; // Needs 0x4010
        Assert.IsFalse(NesRomHeader.TryParse(truncated, out _, out var truncErr));
        StringAssert.Contains(truncErr, "truncated");

        // NES 2.0 extended 12-bit PRG ROM size (MSB in flags9 low nibble: 0x01 -> 257 * 16 KB = 4,210,688 bytes).
        var nes20 = new byte[16 + 257 * 0x4000];
        nes20[0] = (byte)'N';
        nes20[1] = (byte)'E';
        nes20[2] = (byte)'S';
        nes20[3] = 0x1A;
        nes20[4] = 0x01;
        nes20[7] = 0x08;
        nes20[9] = 0x01; // PRG MSB = 1 -> 0x101 = 257 banks
        nes20[12] = 0x01; // PAL timing
        Assert.IsTrue(NesRomHeader.TryParse(nes20, out var parsed, out _));
        Assert.IsTrue(parsed.IsNes20);
        Assert.AreEqual(257 * 0x4000, parsed.PrgRomBytes);
        Assert.AreEqual(NesRegion.Pal, parsed.Region);

        // Unsupported mapper 19 (Namco 163) fails explicitly with clear message & throws NotSupportedException.
        var unsupported = new byte[0x4010];
        unsupported[0] = (byte)'N';
        unsupported[1] = (byte)'E';
        unsupported[2] = (byte)'S';
        unsupported[3] = 0x1A;
        unsupported[4] = 1;
        unsupported[6] = 0x30; // low nibble 3
        unsupported[7] = 0x10; // high nibble 1 -> mapper 19
        Assert.IsFalse(NesMapperCatalog.TryValidateRom(unsupported, out _, out var mapErr));
        StringAssert.Contains(mapErr, "19");
        StringAssert.Contains(mapErr, "Namco 163");
        Assert.ThrowsExactly<NotSupportedException>(() => CreateEmulator(unsupported));
    }

    private static void ConfigureSweepDown(NesApuPulse pulse, int period, int shift)
    {
        pulse.Toggle(true);
        pulse.WriteRegister(0, 0b0011_1111, false); // Duty 0 (only step 1 is high), const vol 15
        pulse.WriteRegister(1, (byte)(0b1000_1000 | shift), false); // Enabled, period 0, negate=1
        pulse.WriteRegister(2, (byte)(period & 0xFF), false);
        pulse.WriteRegister(3, (byte)(0b0000_1000 | ((period >> 8) & 0x07)), false);
    }

    private static void StepDutyToHigh(NesApuPulse pulse)
    {
        for (int i = 0; i < 4096 && pulse.Sample() == 0; i++)
            pulse.Step();
    }

    private static int MeasurePulsePeriod(NesApuPulse pulse)
    {
        // Duty 0 is [0,1,0,0,0,0,0,0]: measure how many Step() calls the single high step lasts.
        while (pulse.Sample() == 0)
            pulse.Step();

        int count = 0;

        while (pulse.Sample() > 0)
        {
            pulse.Step();
            count++;
        }

        // Each duty step lasts (timerPeriod + 1) APU cycles.
        return count - 1;
    }

    private static byte[] CreateNrom(byte[] program)
    {
        var rom = new byte[0x4010];
        rom[0] = (byte)'N';
        rom[1] = (byte)'E';
        rom[2] = (byte)'S';
        rom[3] = 0x1A;
        rom[4] = 1;
        program.CopyTo(rom, 0x10);
        rom[0x10 + 0x3FFC] = 0x00;
        rom[0x10 + 0x3FFD] = 0x80;
        return rom;
    }

    private static NesEmulator CreateEmulator(byte[] rom) =>
        new(rom, new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4], []);
}
