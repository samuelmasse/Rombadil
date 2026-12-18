namespace Rombadil;

[RombadilLoader]
public class RombadilRuntimeLoader(
    RombadilEmulator emulator,
    RombadilAudio audio,
    RombadilBatterySave batterySave,
    RombadilSettings settings)
{
    public void Run()
    {
        audio.ConfigureClock(emulator.CpuHz);
        audio.SetOutputGain(settings.EffectiveAudioGain);
        batterySave.Load();
        audio.Start();
    }
}
