namespace Rombadil;

/// <summary>Loads the embedded pixelated Tom Bombadil icon into a nearest-filtered UI texture.</summary>
[Root]
public class RombadilIconTexture(RootPngs pngs, IGraphics2DBackend graphics) : IDisposable
{
    private Texture2D? texture;

    public Texture2D Texture
    {
        get
        {
            if (texture != null)
                return texture;

            using var stream = typeof(RombadilIconTexture).Assembly.GetManifestResourceStream("Rombadil.Icon.png")
                ?? throw new InvalidOperationException("Missing embedded resource Rombadil.Icon.png.");
            var image = pngs.Read(stream);
            texture = new Texture2D(graphics, (Vec2u)image.Size)
            {
                Pixels = image.Pixels.Span,
                MagFilter = TextureFilter.Nearest,
                MinFilter = TextureFilter.Nearest,
                WrapS = TextureWrap.ClampToEdge,
                WrapT = TextureWrap.ClampToEdge,
            };
            return texture;
        }
    }

    public void Dispose()
    {
        texture?.Dispose();
        texture = null;
    }
}
