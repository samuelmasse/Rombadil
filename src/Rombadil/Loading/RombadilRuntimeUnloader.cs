namespace Rombadil;

[RombadilLoader]
public class RombadilRuntimeUnloader(RombadilAudio audio, RombadilBatterySave batterySave, RombadilScreenTexture screenTexture)
{
    public void Run()
    {
        batterySave.Close();
        audio.Dispose();
        screenTexture.Dispose();
    }
}
