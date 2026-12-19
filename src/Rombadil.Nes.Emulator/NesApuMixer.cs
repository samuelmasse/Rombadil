namespace Rombadil;

internal struct NesApuMixer
{
    private int lastMixKey;
    private float lastCoreOut;
    private int lastSample;

    public static NesApuMixer Create() => new() { lastMixKey = -1 };
    public void Reset() => lastMixKey = -1;

    public int Mix(int p1, int p2, int tri, int noi, int dm, bool hasExpansionAudio, NesMapper mapper)
    {
        int key = p1 | (p2 << 4) | (tri << 8) | (noi << 12) | (dm << 16);

        if (key != lastMixKey)
        {
            lastMixKey = key;
            float pulseMix = p1 + p2;
            float pulseOut = pulseMix == 0f ? 0f : 95.88f / ((8128f / pulseMix) + 100f);
            float tndMix = tri / 8227f + noi / 12241f + dm / 22638f;
            float tndOut = tndMix == 0f ? 0f : 159.79f / ((1f / tndMix) + 100f);
            lastCoreOut = pulseOut + tndOut;
            lastSample = (int)(Math.Clamp(lastCoreOut, 0f, 1f) * short.MaxValue);
        }

        if (!hasExpansionAudio)
            return lastSample;

        return (int)(Math.Clamp(lastCoreOut + mapper.SampleAudio(), 0f, 1f) * short.MaxValue);
    }
}
