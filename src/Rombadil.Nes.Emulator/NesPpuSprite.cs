namespace Rombadil;

public class NesPpuSprite(NesMapper mapper)
{
    private const byte CtrlSpritePatternTable = 0x08;
    private const byte CtrlSprite8x16 = 0x20;
    private const byte SpriteAttrPaletteMask = 0x03;
    private const byte SpriteAttrBehindBg = 0x20;
    private const byte SpriteAttrFlipHorizontal = 0x40;
    private const byte SpriteAttrFlipVertical = 0x80;
    private const int MaxSpritesPerLine = 8;

    private readonly byte[] oam = new byte[256];
    private readonly byte[] secondaryOam = new byte[MaxSpritesPerLine * 4];
    private readonly byte[] spriteShiftLo = new byte[MaxSpritesPerLine];
    private readonly byte[] spriteShiftHi = new byte[MaxSpritesPerLine];
    private readonly byte[] spriteAttr = new byte[MaxSpritesPerLine];
    private readonly byte[] spriteX = new byte[MaxSpritesPerLine];
    private readonly ushort[] spritePatternAddr = new ushort[MaxSpritesPerLine];
    private readonly byte[] spriteLine = new byte[NesPpu.ScreenWidth];

    private int spriteCountForNextLine;
    private bool spriteZeroOnNextLine;
    private int spriteCount;
    private bool spriteZeroOnLine;
    private int pendingDots;

    public bool SpriteZeroOnLine => spriteZeroOnLine;
    public bool HasSprites => spriteCount > 0;
    internal byte[] SpriteLine => spriteLine;

    public ushort GetPatternAddress(int slot) => spritePatternAddr[slot];

    public byte ReadOam(byte addr) => oam[addr];
    public void WriteOam(int addr, byte value) => oam[addr] = value;

    public void Reset()
    {
        spriteCountForNextLine = 0;
        spriteCount = 0;
        spriteZeroOnNextLine = false;
        spriteZeroOnLine = false;
        pendingDots = 0;
        oam.AsSpan().Clear();
        secondaryOam.AsSpan().Clear();
        spriteShiftLo.AsSpan().Clear();
        spriteShiftHi.AsSpan().Clear();
        spriteAttr.AsSpan().Clear();
        spriteX.AsSpan().Clear();
        spritePatternAddr.AsSpan().Clear();
        spriteLine.AsSpan().Clear();
    }

    public void ClearSecondaryOam() => secondaryOam.AsSpan().Fill(0xFF);

    public bool EvaluateForNextLine(int targetLine, byte ctrl)
    {
        int spriteHeight = (ctrl & CtrlSprite8x16) != 0 ? 16 : 8;
        int found = 0;
        spriteZeroOnNextLine = false;
        bool overflow = false;

        for (int n = 0; n < 64; n++)
        {
            int spriteY = oam[n * 4];
            int row = targetLine - (spriteY + 1);
            if (row < 0 || row >= spriteHeight)
                continue;

            if (found >= MaxSpritesPerLine)
            {
                overflow = true;
                break;
            }

            secondaryOam[found * 4 + 0] = oam[n * 4 + 0];
            secondaryOam[found * 4 + 1] = oam[n * 4 + 1];
            secondaryOam[found * 4 + 2] = oam[n * 4 + 2];
            secondaryOam[found * 4 + 3] = oam[n * 4 + 3];
            if (n == 0)
                spriteZeroOnNextLine = true;
            found++;
        }

        spriteCountForNextLine = found;
        return overflow;
    }

    public void LoadShifters(int targetLine, byte ctrl)
    {
        int spriteHeight = (ctrl & CtrlSprite8x16) != 0 ? 16 : 8;
        ushort emptyPatternAddr = spriteHeight == 16
            ? (ushort)0x1FE0
            : (ushort)(((ctrl & CtrlSpritePatternTable) != 0 ? 0x1000 : 0x0000) + 0x0FF0);

        for (int slot = 0; slot < MaxSpritesPerLine; slot++)
        {
            if (slot >= spriteCountForNextLine)
            {
                spriteShiftLo[slot] = 0;
                spriteShiftHi[slot] = 0;
                spriteAttr[slot] = 0;
                spriteX[slot] = 0xFF;
                spritePatternAddr[slot] = emptyPatternAddr;
                continue;
            }

            int spriteY = secondaryOam[slot * 4 + 0];
            byte tileIndex = secondaryOam[slot * 4 + 1];
            byte attr = secondaryOam[slot * 4 + 2];
            byte xPos = secondaryOam[slot * 4 + 3];
            int row = targetLine - (spriteY + 1);

            if ((attr & SpriteAttrFlipVertical) != 0)
                row = spriteHeight - 1 - row;

            ushort patternAddr = ComputePatternAddress(tileIndex, row, spriteHeight, ctrl);
            spritePatternAddr[slot] = patternAddr;
            bool is8x16 = spriteHeight == 16;
            byte patternLow = mapper.ReadChrSprite(patternAddr, is8x16);
            byte patternHigh = mapper.ReadChrSprite((ushort)(patternAddr + 8), is8x16);

            if ((attr & SpriteAttrFlipHorizontal) != 0)
            {
                patternLow = ReverseBits(patternLow);
                patternHigh = ReverseBits(patternHigh);
            }

            spriteShiftLo[slot] = patternLow;
            spriteShiftHi[slot] = patternHigh;
            spriteAttr[slot] = attr;
            spriteX[slot] = xPos;
        }

        spriteCount = spriteCountForNextLine;
        spriteZeroOnLine = spriteZeroOnNextLine;
        pendingDots = 0;
        RebuildSpriteLine(0);
    }

    public void AdvanceDots(int count) => pendingDots += count;

    public void TickShifters() => pendingDots++;

    public (int pixel, int palette, bool behindBg, int slot) SamplePixel()
    {
        FlushPendingDots();

        for (int i = 0; i < spriteCount; i++)
        {
            if (spriteX[i] != 0)
                continue;

            int b0 = (spriteShiftLo[i] >> 7) & 1;
            int b1 = (spriteShiftHi[i] >> 7) & 1;
            int pixel = (b1 << 1) | b0;
            if (pixel == 0)
                continue;

            int palette = spriteAttr[i] & SpriteAttrPaletteMask;
            bool behindBg = (spriteAttr[i] & SpriteAttrBehindBg) != 0;
            return (pixel, palette, behindBg, i);
        }

        return (0, 0, false, -1);
    }

    private void RebuildSpriteLine(int startX)
    {
        spriteLine.AsSpan().Clear();

        for (int slot = spriteCount - 1; slot >= 0; slot--)
        {
            int x0 = startX + spriteX[slot];
            if (x0 >= NesPpu.ScreenWidth)
                continue;

            byte lo = spriteShiftLo[slot];
            byte hi = spriteShiftHi[slot];
            if ((lo | hi) == 0)
                continue;

            byte attr = spriteAttr[slot];
            byte meta = (byte)(((attr & SpriteAttrPaletteMask) << 2)
                | ((attr & SpriteAttrBehindBg) != 0 ? 0x10 : 0)
                | (slot == 0 && spriteZeroOnLine ? 0x20 : 0));
            int end = Math.Min(NesPpu.ScreenWidth, x0 + 8);

            for (int x = x0; x < end; x++)
            {
                int px = ((hi >> 7) << 1) | (lo >> 7);
                if (px != 0)
                    spriteLine[x] = (byte)(px | meta);

                lo <<= 1;
                hi <<= 1;
            }
        }
    }

    private void FlushPendingDots()
    {
        int d = pendingDots;
        if (d == 0)
            return;

        pendingDots = 0;

        for (int i = 0; i < spriteCount; i++)
        {
            int x = spriteX[i];

            if (d <= x)
                spriteX[i] = (byte)(x - d);
            else
            {
                int shift = d - x;
                spriteX[i] = 0;

                if (shift >= 8)
                {
                    spriteShiftLo[i] = 0;
                    spriteShiftHi[i] = 0;
                }
                else
                {
                    spriteShiftLo[i] <<= shift;
                    spriteShiftHi[i] <<= shift;
                }
            }
        }
    }

    private static ushort ComputePatternAddress(byte tileIndex, int row, int spriteHeight, byte ctrl)
    {
        if (spriteHeight == 16)
        {
            int patternTable = (tileIndex & 1) != 0 ? 0x1000 : 0;
            byte topTile = (byte)(tileIndex & 0xFE);
            int bottomOffset = row >= 8 ? 16 : 0;
            return (ushort)(patternTable + topTile * 16 + bottomOffset + (row & 7));
        }

        int tablePtr = (ctrl & CtrlSpritePatternTable) != 0 ? 0x1000 : 0;
        return (ushort)(tablePtr + tileIndex * 16 + row);
    }

    private static byte ReverseBits(byte value)
    {
        value = (byte)(((value & 0xF0) >> 4) | ((value & 0x0F) << 4));
        value = (byte)(((value & 0xCC) >> 2) | ((value & 0x33) << 2));
        value = (byte)(((value & 0xAA) >> 1) | ((value & 0x55) << 1));
        return value;
    }

    public void SaveState(BinaryWriter writer)
    {
        FlushPendingDots();
        writer.Write(oam);
        writer.Write(secondaryOam);
        writer.Write(spriteShiftLo);
        writer.Write(spriteShiftHi);
        writer.Write(spriteAttr);
        writer.Write(spriteX);

        for (int i = 0; i < spritePatternAddr.Length; i++)
            writer.Write(spritePatternAddr[i]);

        writer.Write(spriteCountForNextLine);
        writer.Write(spriteZeroOnNextLine);
        writer.Write(spriteCount);
        writer.Write(spriteZeroOnLine);
    }

    public void LoadState(BinaryReader reader, int scanline, int cycle)
    {
        reader.ReadExactly(oam);
        reader.ReadExactly(secondaryOam);
        reader.ReadExactly(spriteShiftLo);
        reader.ReadExactly(spriteShiftHi);
        reader.ReadExactly(spriteAttr);
        reader.ReadExactly(spriteX);

        for (int i = 0; i < spritePatternAddr.Length; i++)
            spritePatternAddr[i] = reader.ReadUInt16();

        spriteCountForNextLine = reader.ReadInt32();
        spriteZeroOnNextLine = reader.ReadBoolean();
        spriteCount = reader.ReadInt32();
        spriteZeroOnLine = reader.ReadBoolean();
        pendingDots = 0;
        int startX = scanline < NesPpu.ScreenHeight && cycle >= 1 && cycle <= NesPpu.ScreenWidth ? cycle - 1 : 0;
        RebuildSpriteLine(startX);
    }
}
