namespace Rombadil;

[TestClass]
public class NesSecondaryMappersTest
{
    [TestMethod]
    public void Mapper10_Mmc4SwitchesPrgAndLatchesChr()
    {
        var prg = FillBanks(4, 0x4000);
        var chr = FillBanks(8, 0x1000);
        var mmc4 = new NesMapperMmc4(prg, chr, NesMirroring.Horizontal, new(0, 0x2000, 0, 0));

        mmc4.Write(0xA000, 2); // PRG bank 2 at $8000-$BFFF
        Assert.AreEqual((byte)2, mmc4.Read(0x8000));
        Assert.AreEqual((byte)3, mmc4.Read(0xC000)); // Fixed last 16 KB bank

        mmc4.Write(0xB000, 1); // $0000 FD
        mmc4.Write(0xC000, 5); // $0000 FE
        mmc4.Write(0xD000, 2); // $1000 FD
        mmc4.Write(0xE000, 6); // $1000 FE

        // Reading $0FE8 switches latch0 to FE AFTER returning the current byte.
        Assert.AreEqual((byte)1, mmc4.ReadChr(0x0FE8));
        Assert.AreEqual((byte)5, mmc4.ReadChr(0x0000));
        Assert.AreEqual((byte)5, mmc4.ReadChr(0x0FDF)); // Range $0FD8..$0FDF switches back to FD
        Assert.AreEqual((byte)1, mmc4.ReadChr(0x0000));

        Assert.AreEqual((byte)2, mmc4.ReadChr(0x1FE8));
        Assert.AreEqual((byte)6, mmc4.ReadChr(0x1000));
    }

    [TestMethod]
    public void Mapper11_ColorDreamsAndMapper66_GxromBankPrgAndChr()
    {
        var prg = FillBanks(4, 0x8000);
        var chr = FillBanks(4, 0x2000);

        // Color Dreams has bus conflicts: set PRG byte to 0xFF at $8000 so write passes cleanly.
        prg[0] = 0xFF;
        var cd = new NesMapperColorDreams(prg, chr, NesMirroring.Vertical, default);
        cd.Write(0x8000, 0x21); // PRG bank 1, CHR bank 2
        Assert.AreEqual((byte)1, cd.Read(0x8001));
        Assert.AreEqual((byte)2, cd.ReadChr(0x0000));

        var gx = new NesMapperGxrom(FillBanks(4, 0x8000), chr, NesMirroring.Horizontal, default);
        gx.Write(0x8000, 0x32); // PRG bank 3, CHR bank 2
        Assert.AreEqual((byte)3, gx.Read(0x8000));
        Assert.AreEqual((byte)2, gx.ReadChr(0x0000));
    }

    [TestMethod]
    public void Mapper34_SupportsBothBnromAndNina001()
    {
        var prg = FillBanks(4, 0x8000);
        var bnrom = new NesMapperBnromNina(prg, Memory<byte>.Empty, NesMirroring.Vertical, false, new(0, 0, 0x2000, 0));
        bnrom.Write(0x8000, 2);
        Assert.AreEqual((byte)2, bnrom.Read(0x8000));

        var chr = FillBanks(4, 0x1000);
        var nina = new NesMapperBnromNina(prg, chr, NesMirroring.Horizontal, true, new(0x2000, 0, 0, 0));
        nina.WritePrgRam(0x7FFD, 1);
        nina.WritePrgRam(0x7FFE, 2);
        nina.WritePrgRam(0x7FFF, 3);
        Assert.AreEqual((byte)1, nina.Read(0x8000));
        Assert.AreEqual((byte)2, nina.ReadChr(0x0000));
        Assert.AreEqual((byte)3, nina.ReadChr(0x1000));
    }

    [TestMethod]
    public void Mapper69_Fme7BanksPrgChrFiresIrqAndSynthesizes5BAudio()
    {
        var prg = FillBanks(8, 0x2000);
        var chr = FillBanks(16, 0x0400);
        var fme7 = new NesMapperFme7(prg, chr, NesMirroring.Horizontal, new(0, 0x2000, 0, 0));

        // Bank 8: map PRG RAM enabled at $6000-$7FFF.
        WriteFme7(fme7, 8, 0b1100_0000);
        fme7.WritePrgRam(0x6000, 0x7E);
        Assert.AreEqual((byte)0x7E, fme7.ReadPrgRam(0x6000));

        // Bank 8: map PRG ROM bank 5 at $6000-$7FFF.
        WriteFme7(fme7, 8, 5);
        Assert.AreEqual((byte)5, fme7.ReadPrgRam(0x6000));

        // Banks 9..11 PRG ROM + CHR slot 3.
        WriteFme7(fme7, 9, 2);
        WriteFme7(fme7, 10, 4);
        WriteFme7(fme7, 11, 6);
        WriteFme7(fme7, 3, 11);
        Assert.AreEqual((byte)2, fme7.Read(0x8000));
        Assert.AreEqual((byte)4, fme7.Read(0xA000));
        Assert.AreEqual((byte)6, fme7.Read(0xC000));
        Assert.AreEqual((byte)7, fme7.Read(0xE000));
        Assert.AreEqual((byte)11, fme7.ReadChr(0x0C00));

        // IRQ counter = 2 -> decrements 2 -> 1 -> 0 -> 0xFFFF (fires on underflow!).
        WriteFme7(fme7, 14, 2);
        WriteFme7(fme7, 15, 0);
        WriteFme7(fme7, 13, 0x81);
        fme7.StepCpuCycle();
        fme7.StepCpuCycle();
        Assert.IsFalse(fme7.PendingIrq);
        fme7.StepCpuCycle();
        Assert.IsTrue(fme7.PendingIrq);

        // Sunsoft 5B audio channel 0 produces audible samples.
        fme7.Write(0xC000, 0);
        fme7.Write(0xE000, 2);
        fme7.Write(0xC000, 7);
        fme7.Write(0xE000, 0b0011_1110); // Enable channel 0 tone
        fme7.Write(0xC000, 8);
        fme7.Write(0xE000, 15); // Max volume

        float maxSample = 0;

        for (int i = 0; i < 64; i++)
        {
            fme7.StepAudio();
            maxSample = MathF.Max(maxSample, fme7.SampleAudio());
        }

        Assert.IsTrue(maxSample > 0f);
    }

    [TestMethod]
    public void Mapper24And26_Vrc6BanksHandlesSwapFiresIrqAndSynthesizesAudio()
    {
        var prg = FillBanks(8, 0x2000);
        var chr = FillBanks(16, 0x0400);
        var vrc6b = new NesMapperVrc6(prg, chr, NesMirroring.Vertical, swapAddressLines: true, new(0, 0x2000, 0, 0));

        vrc6b.Write(0x8000, 1); // 16 KB bank 1 -> 8 KB banks 2, 3
        vrc6b.Write(0xC000, 5); // 8 KB bank 5 at $C000
        Assert.AreEqual((byte)2, vrc6b.Read(0x8000));
        Assert.AreEqual((byte)3, vrc6b.Read(0xA000));
        Assert.AreEqual((byte)5, vrc6b.Read(0xC000));
        Assert.AreEqual((byte)7, vrc6b.Read(0xE000));

        // On VRC6b (mapper 26), A0/A1 are swapped: $D002 maps to reg 1, $D001 maps to reg 2.
        vrc6b.Write(0xD002, 9);
        Assert.AreEqual((byte)9, vrc6b.ReadChr(0x0400));

        // Cycle-mode IRQ ($F000 latch = 0xFE, $F002 ctrl on VRC6b = reg 1).
        vrc6b.Write(0xF000, 0xFE);
        vrc6b.Write(0xF002, 0b0000_0110); // Cycle mode + Enable
        vrc6b.StepCpuCycle();
        Assert.IsFalse(vrc6b.PendingIrq);
        vrc6b.StepCpuCycle();
        Assert.IsTrue(vrc6b.PendingIrq);

        // VRC6 Pulse 1 & Sawtooth expansion audio (reg 1 is at addr+2, reg 2 is at addr+1 on VRC6b).
        vrc6b.Write(0x9000, 0b1000_1111); // Ignore duty + vol 15
        vrc6b.Write(0x9002, 0x04);
        vrc6b.Write(0x9001, 0x80); // Enable
        vrc6b.StepAudio();
        Assert.IsTrue(vrc6b.SampleAudio() > 0f);
    }

    [TestMethod]
    public void Mapper71_CamericaAndMapper155_Mmc1AWork()
    {
        var camerica = new NesMapperCamerica(FillBanks(4, 0x4000), Memory<byte>.Empty, NesMirroring.Vertical, true, new(0, 0, 0x2000, 0));
        camerica.Write(0xC000, 2);
        camerica.Write(0x9000, 0x10);
        Assert.AreEqual((byte)2, camerica.Read(0x8000));
        Assert.AreEqual((byte)3, camerica.Read(0xC000));
        Assert.AreEqual(0x400, camerica.MapNametableAddr(0x2000)); // SingleScreenHigh

        var mmc1a = new NesMapperMmc1(FillBanks(4, 0x4000), Memory<byte>.Empty, new(0, 0x2000, 0, 0), prgRamAlwaysEnabled: true);

        // Write PRG bank register ($E000) with bit 4 set (0x10), which disables RAM on MMC1B but NOT on MMC1A!
        for (int bit = 0; bit < 5; bit++)
            mmc1a.WritePrgRom(0xE000, (byte)((0x10 >> bit) & 1));

        mmc1a.StepCpuCycle();
        mmc1a.WritePrgRam(0x6000, 0x3C);
        Assert.AreEqual((byte)0x3C, mmc1a.ReadPrgRam(0x6000));
    }

    [TestMethod]
    public void PalRegion_Runs312ScanlinesAnd50HzTiming()
    {
        var rom = new byte[0x4010];
        rom[0] = (byte)'N';
        rom[1] = (byte)'E';
        rom[2] = (byte)'S';
        rom[3] = 0x1A;
        rom[4] = 1;
        rom[7] = 0x08; // NES 2.0
        rom[12] = 0x01; // PAL
        rom[0x10 + 0x00] = 0x4C; // JMP $8000
        rom[0x10 + 0x01] = 0x00;
        rom[0x10 + 0x02] = 0x80;
        rom[0x10 + 0x3FFC] = 0x00;
        rom[0x10 + 0x3FFD] = 0x80;

        var emu = new NesEmulator(rom, new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4], []);
        Assert.AreEqual(NesRegion.Pal, emu.Region);
        Assert.AreEqual(NesEmulator.PalCpuHz, emu.CpuHz);
        Assert.AreEqual(NesEmulator.PalCyclesPerFrame, emu.CyclesPerFrame);

        var samples = new List<int>();
        var emu2 = new NesEmulator(rom, new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4], samples);
        emu2.StepFrame();

        // PAL frame is 312 * 341 / 3 = 35,464 CPU cycles (vs NTSC ~29,780).
        Assert.IsTrue(samples.Count > 34000, $"Expected PAL frame cycles > 34,000, got {samples.Count}.");
    }

    private static void WriteFme7(NesMapperFme7 mapper, byte command, byte value)
    {
        mapper.Write(0x8000, command);
        mapper.Write(0xA000, value);
    }

    private static byte[] FillBanks(int count, int bankSize)
    {
        var data = new byte[count * bankSize];

        for (int bank = 0; bank < count; bank++)
            data.AsSpan(bank * bankSize, bankSize).Fill((byte)bank);

        return data;
    }
}
