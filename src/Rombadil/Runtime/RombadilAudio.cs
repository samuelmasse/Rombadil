namespace Rombadil;

[Rombadil]
public unsafe class RombadilAudio : IDisposable
{
    private const int InternalSampleRate = 96000;

    private readonly Ma ma;
    private readonly RombadilAudioQueue queue = new();
    private readonly MaDeviceDataProc dataCallback;
    private readonly List<int> samples = [];
    private readonly short[] audioChunk = new short[RombadilAudioQueue.AudioChunkSize];
    private AudioState s;

    public List<int> Samples => samples;

    public RombadilAudio(Ma ma)
    {
        this.ma = ma;
        dataCallback = DataCallback;
        s = new()
        {
            SpeedMultiplier = 1.0,
            OutputGain = 1f,
        };
        ConfigureClock(NesEmulator.NtscCpuHz);
    }

    public void ConfigureClock(double cpuHz)
    {
        s.Blip = new(0xFFFFF, cpuHz, InternalSampleRate);
        s.Hermite = new(s.Blip, InternalSampleRate, RombadilAudioQueue.AudioFreq);
    }

    public void SetOutputGain(float gain) => Volatile.Write(ref s.OutputGain, Math.Clamp(gain, 0f, 1f));

    public void Start()
    {
        if (s.Device != null)
            return;

        s.Device = (MaDevice*)NativeMemory.AllocZeroed((nuint)sizeof(MaDevice));
        var config = ma.DeviceConfigInit(MaDeviceType.DeviceTypePlayback);
        config.Playback.Format = MaFormat.FormatS16;
        config.Playback.Channels = 1;
        config.SampleRate = RombadilAudioQueue.AudioFreq;
        config.DataCallback = Marshal.GetFunctionPointerForDelegate(dataCallback);
        config.PerformanceProfile = MaPerformanceProfile.PerformanceProfileLowLatency;

        var initResult = ma.DeviceInit(null, &config, s.Device);

        if (initResult != MaResult.Success)
        {
            NativeMemory.Free(s.Device);
            s.Device = null;
            queue.Reset(0);
            Require("ma_device_init", initResult);
        }

        queue.Configure(s.Device->Playback.InternalPeriodSizeInFrames);
        var startResult = ma.DeviceStart(s.Device);

        if (startResult != MaResult.Success)
        {
            ma.DeviceUninit(s.Device);
            NativeMemory.Free(s.Device);
            s.Device = null;
            queue.Reset(0);
            Require("ma_device_start", startResult);
        }
    }

    public void Pump(double effectiveSpeed)
    {
        if (s.Device == null)
        {
            samples.Clear();
            return;
        }

        ComputeDeltas();
        int queued = queue.UnqueueProcessed();
        effectiveSpeed *= UpdateSpeedMultiplier(queued, DateTime.UtcNow);
        var latency = ObservedLatencyMs(queued, effectiveSpeed);

        if (latency > queue.MaxLatencyMs)
            Drop();

        RefillBuffers(effectiveSpeed);
        queue.ApplyPlayGate();
    }

    public void Drop()
    {
        queue.Drop();
        s.Blip.Clear();
        samples.Clear();
    }

    public void Dispose()
    {
        if (s.Device == null)
            return;

        ma.DeviceUninit(s.Device);
        NativeMemory.Free(s.Device);
        s.Device = null;
        queue.Reset(0);
    }

    private void DataCallback(MaDevice* pDevice, nint pOutput, nint pInput, uint frameCount)
    {
        if (pOutput == 0 || frameCount == 0)
            return;

        ArgumentOutOfRangeException.ThrowIfGreaterThan(frameCount, (uint)int.MaxValue);
        var output = new Span<short>((void*)pOutput, (int)frameCount);
        queue.Drain(output, Volatile.Read(ref s.OutputGain));
    }

    private void ComputeDeltas()
    {
        for (int i = 0; i < samples.Count; i++)
        {
            int currentMix = samples[i];
            int delta = currentMix - s.LastMix;

            if (delta == 0)
                continue;

            s.Blip.AddDelta((uint)i, delta);
            s.LastMix = currentMix;
        }

        s.Blip.EndFrame((uint)samples.Count);
        samples.Clear();
    }

    private double UpdateSpeedMultiplier(int queued, DateTime time)
    {
        double targetMultiplier = 1;

        if (queued < queue.HardLowWatermark)
            targetMultiplier = 1 - 1 / 256f;
        else if (queued < queue.SoftLowWatermark)
            targetMultiplier = 1 - 1 / 512f;
        else if (queued > queue.HardHighWatermark)
            targetMultiplier = 1 + 1 / 256f;
        else if (queued > queue.SoftHighWatermark)
            targetMultiplier = 1 + 1 / 512f;

        if (targetMultiplier != s.SpeedMultiplier && (time - s.SpeedMultiplierTime).TotalSeconds > 1)
        {
            s.SpeedMultiplier = targetMultiplier;
            s.SpeedMultiplierTime = time;
        }

        return s.SpeedMultiplier;
    }

    private double ObservedLatencyMs(int queued, double effectiveSpeed)
    {
        if (effectiveSpeed <= 0)
            effectiveSpeed = 1;

        double blipDrainRate = InternalSampleRate * effectiveSpeed;
        double chunkMs = RombadilAudioQueue.AudioChunkSize * 1000.0 / RombadilAudioQueue.AudioFreq;
        return s.Blip.SamplesAvail * 1000.0 / blipDrainRate + queued * chunkMs;
    }

    private void RefillBuffers(double effectiveSpeed)
    {
        int chunkSize = RombadilAudioQueue.AudioChunkSize;
        double ratio = (double)InternalSampleRate / RombadilAudioQueue.AudioFreq;
        int neededBlipSamples = (int)Math.Ceiling(chunkSize * ratio * effectiveSpeed) + 1;

        while (queue.FreeCount > 0 && s.Blip.SamplesAvail >= neededBlipSamples)
        {
            int read = s.Hermite.Read(audioChunk.AsSpan(0, chunkSize), effectiveSpeed);

            if (read == 0)
                break;

            queue.Enqueue(audioChunk.AsSpan(0, read));

            if (read < chunkSize)
                break;
        }
    }

    private void Require(string name, MaResult result)
    {
        if (result == MaResult.Success)
            return;

        ma.ResultDescription(result, out var description);
        throw new InvalidOperationException($"{name} failed: {description ?? result.ToString()}.");
    }

    private struct AudioState
    {
        public Blip Blip;
        public HermiteResampler Hermite;
        public MaDevice* Device;
        public int LastMix;
        public double SpeedMultiplier;
        public DateTime SpeedMultiplierTime;
        public float OutputGain;
    }
}
