namespace Rombadil;

/// <summary>Double-buffered nearest-filtered NES framebuffer texture backed by the active graphics API.</summary>
[Rombadil]
public class RombadilScreenTexture(IGraphics2DBackend graphics) : IDisposable
{
    private readonly Texture2D[] textures = [CreateTexture(graphics), CreateTexture(graphics)];
    private int index;

    public Texture2D Texture => textures[index];

    public void Upload(ReadOnlySpan<byte> pixels)
    {
        index ^= 1;
        textures[index].SetPixels(pixels);
    }

    public void Dispose()
    {
        for (var i = 0; i < textures.Length; i++)
            textures[i].Dispose();
    }

    private static Texture2D CreateTexture(IGraphics2DBackend graphics) => new(graphics, (NesPpu.ScreenWidth, NesPpu.ScreenHeight))
    {
        MinFilter = TextureFilter.Nearest,
        MagFilter = TextureFilter.Nearest,
        WrapS = TextureWrap.ClampToEdge,
        WrapT = TextureWrap.ClampToEdge
    };
}
