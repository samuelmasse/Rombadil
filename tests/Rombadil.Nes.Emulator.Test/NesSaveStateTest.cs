namespace Rombadil;

[TestClass]
public class NesSaveStateTest
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(4)]
    [DataRow(5)]
    [DataRow(24)]
    [DataRow(69)]
    public void SaveState_RoundTripsDeterministicallyAcrossMappers(int mapperNumber)
    {
        byte[] rom = CreateCounterRom(mapperNumber);
        var fb = new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4];
        var emu = new NesEmulator(rom, fb, []);

        emu.StepFrame();
        emu.StepFrame();
        byte[] snapshot = emu.SaveState();

        // Advance 3 more frames and record post-state memory + framebuffer.
        emu.StepFrame();
        emu.StepFrame();
        emu.StepFrame();
        byte expectedRam0 = emu.PeekCpuMemory(0x0000);
        byte expectedRam1 = emu.PeekCpuMemory(0x0001);
        byte[] expectedFb = [.. fb];

        // Corrupt runtime by stepping further, then restore snapshot and re-run 3 frames.
        emu.StepFrame();
        emu.StepFrame();
        Assert.IsTrue(emu.TryLoadState(snapshot, out var error), error);

        emu.StepFrame();
        emu.StepFrame();
        emu.StepFrame();

        Assert.AreEqual(expectedRam0, emu.PeekCpuMemory(0x0000));
        Assert.AreEqual(expectedRam1, emu.PeekCpuMemory(0x0001));
        CollectionAssert.AreEqual(expectedFb, fb);
    }

    [TestMethod]
    public void SaveState_RejectsCorruptWrongRomAndWrongRegionWithoutMutatingState()
    {
        byte[] romA = CreateCounterRom(0);
        byte[] romB = CreateCounterRom(0);
        romB[0x10 + 0x100] = 0x77;

        var fb = new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4];
        var emuA = new NesEmulator(romA, fb, []);
        emuA.StepFrame();
        byte ramBefore = emuA.PeekCpuMemory(0x0000);
        byte[] stateA = emuA.SaveState();

        // Bad magic
        Assert.IsFalse(emuA.TryLoadState(new byte[100], out var badMagic));
        StringAssert.Contains(badMagic, "valid Rombadil save state");

        // Tampered payload byte -> checksum mismatch
        byte[] tampered = [.. stateA];
        tampered[^1] ^= 0xFF;
        Assert.IsFalse(emuA.TryLoadState(tampered, out var badHash));
        StringAssert.Contains(badHash, "checksum");

        // Wrong ROM
        var emuB = new NesEmulator(romB, new byte[fb.Length], []);
        Assert.IsFalse(emuB.TryLoadState(stateA, out var wrongRom));
        StringAssert.Contains(wrongRom, "different ROM");

        // Wrong region
        var emuPal = new NesEmulator(romA, new byte[fb.Length], [], NesRegion.Pal);
        Assert.IsFalse(emuPal.TryLoadState(stateA, out var wrongRegion));
        StringAssert.Contains(wrongRegion, "timing");

        // Live emulator state untouched after rejected loads.
        Assert.AreEqual(ramBefore, emuA.PeekCpuMemory(0x0000));
    }

    [TestMethod]
    public void PalettePresets_ReturnDistinctRgbTables()
    {
        byte[] composite = NesPpuPalette.GetRgb(NesPalettePreset.Composite);
        byte[] smooth = NesPpuPalette.GetRgb(NesPalettePreset.Smooth);
        byte[] sharp = NesPpuPalette.GetRgb(NesPalettePreset.Sharp);
        byte[] gray = NesPpuPalette.GetRgb(NesPalettePreset.Grayscale);

        Assert.AreEqual(8 * 64 * 3, composite.Length);
        Assert.AreEqual(8 * 64 * 3, smooth.Length);
        Assert.AreEqual(8 * 64 * 3, sharp.Length);
        Assert.AreEqual(8 * 64 * 3, gray.Length);
        Assert.IsFalse(composite.AsSpan().SequenceEqual(smooth));
        Assert.IsFalse(composite.AsSpan().SequenceEqual(sharp));

        // Grayscale color index 1 (blue in composite) has R == G == B.
        Assert.AreEqual(gray[3], gray[4]);
        Assert.AreEqual(gray[4], gray[5]);
    }

    private static byte[] CreateCounterRom(int mapperNumber)
    {
        // 32 KB PRG (2x16 KB) + 8 KB CHR so every mapper maps last bank cleanly at $E000-$FFFF.
        var rom = new byte[16 + 0x8000 + 0x2000];
        rom[0] = (byte)'N';
        rom[1] = (byte)'E';
        rom[2] = (byte)'S';
        rom[3] = 0x1A;
        rom[4] = 2;
        rom[5] = 1;
        rom[6] = (byte)((mapperNumber & 0x0F) << 4);
        rom[7] = (byte)(mapperNumber & 0xF0);

        // Place small counter loop at $E000 (offset 0x6000 in 32 KB PRG).
        byte[] program =
        [
            0xE6, 0x00,             // INC $00
            0xD0, 0x02,             // BNE +2
            0xE6, 0x01,             // INC $01
            0x4C, 0x00, 0xE0,       // JMP $E000
        ];
        program.CopyTo(rom, 16 + 0x6000);
        rom[16 + 0x7FFC] = 0x00;
        rom[16 + 0x7FFD] = 0xE0;
        return rom;
    }
}
