namespace Rombadil;

internal class RombadilAudioQueue
{
    public const int AudioFreq = 44100;
    public const int AudioChunkSize = 173;
    private const int MinimumAudioBufferCount = 12;
    private const int MinimumPlayGate = 9;
    private const int MaxAudioBufferCount = 256;
    private const double MinimumMaxLatencyMs = 70;
    private const double ChunkMs = AudioChunkSize * 1000.0 / AudioFreq;

    private readonly Lock audioLock = new();
    private readonly Queue<int> freeBuffers = new();
    private QueueState s = new()
    {
        PlayGate = MinimumPlayGate,
        HardLowWatermark = 3,
        SoftLowWatermark = 6,
        SoftHighWatermark = 8,
        HardHighWatermark = 11,
        MaxLatencyMs = MinimumMaxLatencyMs,
        Buffers = [],
        QueuedBuffers = [],
    };

    public int FreeCount => freeBuffers.Count;
    public int HardLowWatermark => s.HardLowWatermark;
    public int SoftLowWatermark => s.SoftLowWatermark;
    public int SoftHighWatermark => s.SoftHighWatermark;
    public int HardHighWatermark => s.HardHighWatermark;
    public double MaxLatencyMs => s.MaxLatencyMs;

    public void Configure(uint devicePeriodSizeInFrames)
    {
        var gulp = devicePeriodSizeInFrames > 0
            ? devicePeriodSizeInFrames > int.MaxValue ? int.MaxValue : (int)devicePeriodSizeInFrames
            : AudioChunkSize;

        var chunksPerGulp = (gulp + AudioChunkSize - 1) / AudioChunkSize;
        var gate = Math.Max(MinimumPlayGate, (3 * chunksPerGulp + 1) / 2);
        var minCount = Math.Max(gate + 3, Math.Max(MinimumAudioBufferCount, gate + chunksPerGulp + 1));
        var count = Math.Clamp(minCount, MinimumAudioBufferCount, MaxAudioBufferCount);

        if (gate > count - 1)
            gate = count - 1;

        s.MaxLatencyMs = Math.Max(MinimumMaxLatencyMs, count * ChunkMs + gulp * 1000.0 / AudioFreq + 30);
        s.HardLowWatermark = count / 4;
        s.SoftLowWatermark = count / 2;
        s.SoftHighWatermark = count * 2 / 3;
        s.HardHighWatermark = count * 11 / 12;
        s.PlayGate = gate;

        Reset(count);
    }

    public void Reset(int bufferCount)
    {
        lock (audioLock)
        {
            s.Buffers = new AudioBuffer[bufferCount];
            s.QueuedBuffers = new int[bufferCount];
            freeBuffers.Clear();

            for (var i = 0; i < bufferCount; i++)
            {
                s.Buffers[i] = new();
                freeBuffers.Enqueue(i);
            }

            s.QueuedBufferCount = 0;
            s.ProcessedBufferCount = 0;
            s.ActiveBufferOffset = 0;
            s.Playing = false;
            s.PlaybackWasActive = false;
        }
    }

    public void Drop()
    {
        lock (audioLock)
        {
            s.Playing = false;
            s.PlaybackWasActive = false;

            for (var i = 0; i < s.QueuedBufferCount; i++)
                freeBuffers.Enqueue(s.QueuedBuffers[i]);

            s.QueuedBufferCount = 0;
            s.ProcessedBufferCount = 0;
            s.ActiveBufferOffset = 0;
        }
    }

    public int UnqueueProcessed()
    {
        lock (audioLock)
        {
            if (s.Playing || s.PlaybackWasActive)
            {
                var processed = Math.Min(s.ProcessedBufferCount, s.QueuedBufferCount);

                for (var i = 0; i < processed; i++)
                    freeBuffers.Enqueue(s.QueuedBuffers[i]);

                var remaining = s.QueuedBufferCount - processed;

                if (remaining > 0 && processed > 0)
                    s.QueuedBuffers.AsSpan(processed, remaining).CopyTo(s.QueuedBuffers.AsSpan(0, remaining));

                s.QueuedBufferCount = remaining;
                s.ProcessedBufferCount = 0;
            }

            return s.QueuedBufferCount;
        }
    }

    public void Enqueue(ReadOnlySpan<short> chunk)
    {
        int bufferIndex = freeBuffers.Dequeue();
        s.Buffers[bufferIndex].Set(chunk);

        lock (audioLock)
            s.QueuedBuffers[s.QueuedBufferCount++] = bufferIndex;
    }

    public void ApplyPlayGate()
    {
        lock (audioLock)
        {
            if (!s.Playing && s.QueuedBufferCount > s.PlayGate)
                s.Playing = true;

            s.PlaybackWasActive = s.Playing;
        }
    }

    public void Drain(Span<short> output, float gain)
    {
        var outputOffset = 0;
        var remaining = output.Length;

        lock (audioLock)
        {
            if (s.Playing)
                DrainQueued(output, ref outputOffset, ref remaining, gain);

            if (s.Playing && s.ProcessedBufferCount >= s.QueuedBufferCount)
                s.Playing = false;
        }

        if (remaining > 0)
            output.Slice(outputOffset, remaining).Clear();
    }

    private void DrainQueued(Span<short> output, ref int outputOffset, ref int remaining, float gain)
    {
        while (remaining > 0 && s.ProcessedBufferCount < s.QueuedBufferCount)
        {
            var buffer = s.Buffers[s.QueuedBuffers[s.ProcessedBufferCount]];
            var available = buffer.Length - s.ActiveBufferOffset;
            var count = Math.Min(available, remaining);
            var src = buffer.Data.AsSpan(s.ActiveBufferOffset, count);
            var dst = output.Slice(outputOffset, count);

            if (gain <= 0f)
                dst.Clear();
            else if (gain >= 0.999f)
                src.CopyTo(dst);
            else
            {
                for (int i = 0; i < count; i++)
                    dst[i] = (short)Math.Clamp((int)(src[i] * gain), short.MinValue, short.MaxValue);
            }

            outputOffset += count;
            remaining -= count;
            s.ActiveBufferOffset += count;

            if (s.ActiveBufferOffset < buffer.Length)
                continue;

            s.ProcessedBufferCount++;
            s.ActiveBufferOffset = 0;
        }
    }

    private class AudioBuffer
    {
        private readonly short[] data = new short[AudioChunkSize];
        private int length;

        public short[] Data => data;
        public int Length => length;

        public void Set(ReadOnlySpan<short> source)
        {
            source.CopyTo(data);
            length = source.Length;
        }
    }

    private struct QueueState
    {
        public AudioBuffer[] Buffers;
        public int[] QueuedBuffers;
        public int QueuedBufferCount;
        public int ProcessedBufferCount;
        public int ActiveBufferOffset;
        public int PlayGate;
        public int HardLowWatermark;
        public int SoftLowWatermark;
        public int SoftHighWatermark;
        public int HardHighWatermark;
        public double MaxLatencyMs;
        public bool Playing;
        public bool PlaybackWasActive;
    }
}
