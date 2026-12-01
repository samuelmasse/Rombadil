namespace Rombadil;

[Rombadil]
public class RombadilScreenTexture(RombadilGl gl)
{
    private readonly Texture2D texture = new(new OpenGLTextureBackend(gl, (NesPpu.ScreenWidth, NesPpu.ScreenHeight)))
    {
        MinFilter = TextureFilter.Nearest,
        MagFilter = TextureFilter.Nearest,
        WrapS = TextureWrap.ClampToEdge,
        WrapT = TextureWrap.ClampToEdge
    };

    public Texture2D Texture => texture;

    public void Upload(ReadOnlySpan<byte> pixels) => texture.SetPixels(pixels);
}
