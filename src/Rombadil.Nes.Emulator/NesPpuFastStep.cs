namespace Rombadil;

internal class NesPpuFastStep(
    NesMapper mapper,
    NesPpuBackground bg,
    NesPpuSprite sprites,
    NesPpuOutput output,
    int preRenderScanline)
{
    private const int ScreenWidth = NesPpu.ScreenWidth;
    private const int ScreenHeight = NesPpu.ScreenHeight;
    private const int VBlankStartScanline = 241;
    private const int CyclesPerScanline = 341;
    private const byte CtrlNmiEnable = 0x80;
    private const byte StatusSpriteOverflow = 0x20;

    private readonly bool tracksPpuAddress = mapper.TracksPpuAddress;
    private readonly bool tracksScanline = mapper.TracksScanline;

    public long NextEventPpuCycle(in NesPpuState s, bool frameCompleted)
    {
        if (s.NmiDelay > 0 || s.NmiPending || frameCompleted || mapper.CanRaisePpuIrqImmediately)
            return s.Cycles + 1;

        long minDots = (long)(preRenderScanline - s.Scanline) * CyclesPerScanline + (CyclesPerScanline - 4 - s.Cycle);
        if (minDots <= 0)
            return s.Cycles + 1;

        if ((s.Ctrl & CtrlNmiEnable) != 0 && !s.VBlankSuppressed
            && (s.Scanline < VBlankStartScanline || (s.Scanline == VBlankStartScanline && s.Cycle <= 1)))
        {
            long toNmi = (long)(VBlankStartScanline - s.Scanline) * CyclesPerScanline + (1 - s.Cycle);
            if (toNmi < minDots)
                minDots = Math.Max(1, toNmi);
        }

        if (mapper.HasPpuIrqEnabled)
        {
            long toLineEnd = CyclesPerScanline - s.Cycle;
            if (toLineEnd < minDots)
                minDots = Math.Max(1, toLineEnd);
        }

        return s.Cycles + minDots;
    }

    public bool TryStepSpan(ref NesPpuState s, long remaining, bool rendering)
    {
        if (s.NmiDelay != 0)
            return false;

        int scanline = s.Scanline;

        if (scanline < ScreenHeight)
        {
            if (s.Cycle == 0)
            {
                s.Cycle = 1;
                s.Cycles++;
                s.RenderingPreviousCycle = rendering;
                return true;
            }

            if (s.Cycle <= ScreenWidth)
            {
                int count = (int)Math.Min(ScreenWidth + 1 - s.Cycle, remaining);
                StepVisiblePixels(ref s, count, rendering);
                return true;
            }

            return SkipVisibleHBlank(ref s, remaining, rendering);
        }

        return scanline < preRenderScanline && SkipVBlankSpan(ref s, scanline, remaining, rendering);
    }

    private void StepVisiblePixels(ref NesPpuState s, int count, bool rendering)
    {
        if (s.Cycle == 1)
            sprites.ClearSecondaryOam();

        if (rendering)
            output.RenderVisibleSpan(s.Scanline, s.Cycle, count, ref s, tracksScanline, mapper);
        else
            output.FillBlankSpan(s.Scanline, s.Cycle - 1, count, ref s);

        sprites.AdvanceDots(count);
        s.Cycle += count;
        s.Cycles += count;
        s.RenderingPreviousCycle = rendering;
    }

    private bool SkipVisibleHBlank(ref NesPpuState s, long remaining, bool rendering)
    {
        if (s.Cycle == 257 && remaining >= 64)
        {
            if (rendering)
                bg.RunPipeline(257, false, s.Ctrl, s.Cycles);

            if (sprites.EvaluateForNextLine(s.Scanline + 1, s.Ctrl))
                s.Status |= StatusSpriteOverflow;

            sprites.LoadShifters(s.Scanline + 1, s.Ctrl);

            if (rendering && tracksPpuAddress)
                NotifyAllSpriteFetchAddresses(s.Cycles);

            s.Cycle = 321;
            s.Cycles += 64;
            s.RenderingPreviousCycle = rendering;
            return true;
        }

        if (s.Cycle >= 258 && s.Cycle <= 320 && (!rendering || !tracksPpuAddress))
        {
            int skip = (int)Math.Min(321 - s.Cycle, remaining);
            s.Cycle += skip;
            s.Cycles += skip;
            s.RenderingPreviousCycle = rendering;
            return true;
        }

        if (s.Cycle >= 321 && s.Cycle <= 336)
        {
            if (!rendering)
            {
                int skip = (int)Math.Min(337 - s.Cycle, remaining);
                s.Cycle += skip;
                s.Cycles += skip;
                s.RenderingPreviousCycle = rendering;
                return true;
            }

            if (((s.Cycle - 321) & 7) == 0 && remaining >= 8)
            {
                bg.StepPrefetchTile8(s.Ctrl, s.Cycles);
                s.Cycle += 8;
                s.Cycles += 8;
                s.RenderingPreviousCycle = true;
                return true;
            }

            return false;
        }

        if (s.Cycle >= 337 && s.Cycle <= 340)
        {
            int skip = (int)Math.Min(CyclesPerScanline - s.Cycle, remaining);
            s.Cycle += skip;
            s.Cycles += skip;
            s.RenderingPreviousCycle = rendering;

            if (s.Cycle == CyclesPerScanline)
            {
                s.Cycle = 0;
                s.Scanline++;

                if (s.Scanline == 240 && tracksScanline)
                    mapper.NotifyScanline(240);
            }

            return true;
        }

        return false;
    }

    private bool SkipVBlankSpan(ref NesPpuState s, int scanline, long remaining, bool rendering)
    {
        long skip = 0;

        if (scanline == 240)
            skip = Math.Min(CyclesPerScanline - s.Cycle, remaining);
        else if (scanline > VBlankStartScanline || s.Cycle >= 2)
        {
            long dotsToPreRender = (long)(preRenderScanline - scanline) * CyclesPerScanline - s.Cycle;
            skip = Math.Min(dotsToPreRender, remaining);
        }

        if (skip <= 0)
            return false;

        s.Cycles += skip;
        long total = s.Cycle + skip;
        s.Scanline += (int)(total / CyclesPerScanline);
        s.Cycle = (int)(total % CyclesPerScanline);
        s.RenderingPreviousCycle = rendering;
        return true;
    }

    private void NotifyAllSpriteFetchAddresses(long startPpuCycle)
    {
        for (int slot = 0; slot < 8; slot++)
        {
            long baseCycle = startPpuCycle + slot * 8;
            ushort patAddr = sprites.GetPatternAddress(slot);
            mapper.NotifyPpuAddress(0x2000, baseCycle);
            mapper.NotifyPpuAddress(0x23C0, baseCycle + 2);
            mapper.NotifyPpuAddress(patAddr, baseCycle + 4);
            mapper.NotifyPpuAddress((ushort)(patAddr + 8), baseCycle + 6);
        }
    }
}
