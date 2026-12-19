namespace Rombadil;

internal class NesPpuOutput(NesPpuMemory memory, NesPpuBackground bg, NesPpuSprite sprites)
{
    private const byte MaskGrayscale = 0x01;
    private const byte MaskShowBgLeft = 0x02;
    private const byte MaskShowSpriteLeft = 0x04;
    private const byte MaskShowBg = 0x08;
    private const byte MaskShowSprites = 0x10;
    private const byte MaskEmphasisShift = 5;
    private const byte StatusSpriteZeroHit = 0x40;

    private readonly byte[] backBuffer = new byte[NesPpu.ScreenWidth * NesPpu.ScreenHeight * 4];
    private uint[] paletteRgba = NesPpuPalette.Rgba;

    public void SetPalette(NesPalettePreset preset) => paletteRgba = NesPpuPalette.GetRgba(preset);
    public void Clear() => backBuffer.AsSpan().Clear();
    public void Present(Memory<byte> framebuffer) => backBuffer.AsMemory().CopyTo(framebuffer);
    public void SaveState(BinaryWriter writer) => writer.Write(backBuffer);

    public void LoadState(BinaryReader reader, Memory<byte> framebuffer)
    {
        reader.ReadExactly(backBuffer);
        backBuffer.AsMemory().CopyTo(framebuffer);
    }

    public void OutputPixel(int xScreen, int yScreen, ref NesPpuState s)
    {
        byte mask = s.Mask;
        bool showBg = (mask & MaskShowBg) != 0;
        bool showSprites = (mask & MaskShowSprites) != 0;
        byte colorMask = (mask & MaskGrayscale) != 0 ? (byte)0x30 : (byte)0x3F;
        int emphasisBase = ((mask >> MaskEmphasisShift) & 7) * 64;
        Span<uint> pixels = MemoryMarshal.Cast<byte, uint>(backBuffer);

        if (!showBg && !showSprites)
        {
            byte blankColor = memory.ReadPalette(SelectForcedBlankingPaletteAddress());
            pixels[yScreen * NesPpu.ScreenWidth + xScreen] = paletteRgba[emphasisBase + (blankColor & colorMask)];
            return;
        }

        bool showBgLeft = (mask & MaskShowBgLeft) != 0;
        bool showSpriteLeft = (mask & MaskShowSpriteLeft) != 0;
        int fineX = bg.FineX;
        int bgData = showBg && (xScreen >= 8 || showBgLeft) ? bg.SamplePixelPacked(15 - fineX, 7 - fineX) : 0;
        byte sp = showSprites && sprites.HasSprites && (xScreen >= 8 || showSpriteLeft) ? sprites.SpriteLine[xScreen] : (byte)0;

        if ((sp & 0x20) != 0 && bgData != 0 && xScreen < 255 && (xScreen >= 8 || (showBgLeft && showSpriteLeft)))
            s.Status |= StatusSpriteZeroHit;

        int palIdx = SelectPaletteIndex(bgData, sp);
        pixels[yScreen * NesPpu.ScreenWidth + xScreen] = paletteRgba[emphasisBase + (memory.PaletteRam[palIdx] & colorMask)];
    }

    public void FillBlankSpan(int yScreen, int xStart, int count, ref NesPpuState s)
    {
        byte mask = s.Mask;
        byte colorMask = (mask & MaskGrayscale) != 0 ? (byte)0x30 : (byte)0x3F;
        int emphasisBase = ((mask >> MaskEmphasisShift) & 7) * 64;
        byte blankColor = memory.ReadPalette(SelectForcedBlankingPaletteAddress());
        uint rgba = paletteRgba[emphasisBase + (blankColor & colorMask)];
        MemoryMarshal.Cast<byte, uint>(backBuffer).Slice(yScreen * NesPpu.ScreenWidth + xStart, count).Fill(rgba);
    }

    public void RenderVisibleSpan(int scanline, int startCycle, int count, ref NesPpuState s, bool tracksScanline, NesMapper mapper)
    {
        Span<uint> row = MemoryMarshal.Cast<byte, uint>(backBuffer).Slice(scanline * NesPpu.ScreenWidth, NesPpu.ScreenWidth);
        byte mask = s.Mask;
        ReadOnlySpan<uint> palRgba = paletteRgba.AsSpan(((mask >> MaskEmphasisShift) & 7) * 64, 64);
        byte colorMask = (mask & MaskGrayscale) != 0 ? (byte)0x30 : (byte)0x3F;
        bool showBg = (mask & MaskShowBg) != 0;
        bool showSprites = (mask & MaskShowSprites) != 0;
        bool showBgLeft = (mask & MaskShowBgLeft) != 0;
        bool showSpriteLeft = (mask & MaskShowSpriteLeft) != 0;
        byte[] palRam = memory.PaletteRam;
        byte[] spriteLine = sprites.SpriteLine;
        bool hasSprites = showSprites && sprites.HasSprites;
        int fineX = bg.FineX;
        int bgBit = 15 - fineX;
        int attrBit = 7 - fineX;
        byte ctrl = s.Ctrl;
        long ppuCycle = s.Cycles;
        int c = startCycle;
        int endCycle = startCycle + count;

        while (c < endCycle)
        {
            if (((c - 1) & 7) == 0 && endCycle - c >= 8)
            {
                int x = c - 1;
                bool bgVisible = showBg && (x >= 8 || showBgLeft);
                bool spVisible = hasSprites && (x >= 8 || showSpriteLeft);

                if (bgVisible)
                {
                    bg.SampleTile8(fineX, out int pLo, out int pHi, out int aLo, out int aHi);

                    if (!spVisible)
                        RenderBgTile8(row, x, pLo, pHi, aLo, aHi, palRam, palRgba, colorMask);
                    else
                        RenderBgSpriteTile8(row, x, pLo, pHi, aLo, aHi, spriteLine, palRam, palRgba, colorMask, ref s);
                }
                else
                    RenderNoBgTile8(row, x, spVisible, spriteLine, palRam, palRgba, colorMask);

                bg.StepTile8(c, ctrl, ppuCycle, tracksScanline, scanline);
                c += 8;
                ppuCycle += 8;
                continue;
            }

            int pxX = c - 1;
            int bgData = showBg && (pxX >= 8 || showBgLeft) ? bg.SamplePixelPacked(bgBit, attrBit) : 0;
            byte sp = hasSprites && (pxX >= 8 || showSpriteLeft) ? spriteLine[pxX] : (byte)0;

            if ((sp & 0x20) != 0 && bgData != 0 && pxX < 255 && (pxX >= 8 || (showBgLeft && showSpriteLeft)))
                s.Status |= StatusSpriteZeroHit;

            row[pxX] = palRgba[palRam[SelectPaletteIndex(bgData, sp)] & colorMask];

            if (c == 4 && tracksScanline)
                mapper.NotifyScanline(scanline);

            bg.StepActiveCycle(c, ctrl, ppuCycle);
            c++;
            ppuCycle++;
        }
    }

    private static void RenderBgTile8(
        Span<uint> row,
        int x,
        int pLo,
        int pHi,
        int aLo,
        int aHi,
        byte[] palRam,
        ReadOnlySpan<uint> palRgba,
        byte colorMask)
    {
        if ((pLo | pHi) == 0)
        {
            row.Slice(x, 8).Fill(palRgba[palRam[0] & colorMask]);
            return;
        }

        for (int k = 0; k < 8; k++)
        {
            int px = ((pHi & 0x80) >> 6) | ((pLo & 0x80) >> 7);
            int idx = px == 0 ? 0 : (((aHi & 0x80) >> 4) | ((aLo & 0x80) >> 5) | px);
            row[x + k] = palRgba[palRam[idx] & colorMask];
            pLo <<= 1;
            pHi <<= 1;
            aLo <<= 1;
            aHi <<= 1;
        }
    }

    private static void RenderBgSpriteTile8(
        Span<uint> row,
        int x,
        int pLo,
        int pHi,
        int aLo,
        int aHi,
        byte[] spriteLine,
        byte[] palRam,
        ReadOnlySpan<uint> palRgba,
        byte colorMask,
        ref NesPpuState s)
    {
        for (int k = 0; k < 8; k++)
        {
            int px = ((pHi & 0x80) >> 6) | ((pLo & 0x80) >> 7);
            int bgData = px == 0 ? 0 : (((aHi & 0x80) >> 4) | ((aLo & 0x80) >> 5) | px);
            int xk = x + k;
            byte sp = spriteLine[xk];

            if ((sp & 0x20) != 0 && bgData != 0 && xk < 255)
                s.Status |= StatusSpriteZeroHit;

            row[xk] = palRgba[palRam[SelectPaletteIndex(bgData, sp)] & colorMask];
            pLo <<= 1;
            pHi <<= 1;
            aLo <<= 1;
            aHi <<= 1;
        }
    }

    private static void RenderNoBgTile8(
        Span<uint> row,
        int x,
        bool spVisible,
        byte[] spriteLine,
        byte[] palRam,
        ReadOnlySpan<uint> palRgba,
        byte colorMask)
    {
        if (!spVisible)
        {
            row.Slice(x, 8).Fill(palRgba[palRam[0] & colorMask]);
            return;
        }

        for (int k = 0; k < 8; k++)
        {
            byte sp = spriteLine[x + k];
            int idx = sp == 0 ? 0 : (0x10 | (sp & 0x0F));
            row[x + k] = palRgba[palRam[idx] & colorMask];
        }
    }

    private ushort SelectForcedBlankingPaletteAddress() => (bg.Address & 0x3F00) == 0x3F00 ? bg.Address : (ushort)0x3F00;

    private static int SelectPaletteIndex(int bgData, byte sp)
    {
        if (bgData == 0)
            return sp == 0 ? 0 : 0x10 | (sp & 0x0F);

        if (sp == 0 || (sp & 0x10) != 0)
            return bgData;

        return 0x10 | (sp & 0x0F);
    }
}
