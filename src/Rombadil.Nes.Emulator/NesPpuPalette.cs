namespace Rombadil;

public static class NesPpuPalette
{
    private static readonly (byte R, byte G, byte B)[] compositeBase =
    [
        ( 84,  84,  84), (  0,  30, 116), (  8,  16, 144), ( 48,   0, 136),
        ( 68,   0, 100), ( 92,   0,  48), ( 84,   4,   0), ( 60,  24,   0),
        ( 32,  42,   0), (  8,  58,   0), (  0,  64,   0), (  0,  60,   0),
        (  0,  50,  60), (  0,   0,   0), (  0,   0,   0), (  0,   0,   0),
        (152, 150, 152), (  8,  76, 196), ( 48,  50, 236), ( 92,  30, 228),
        (136,  20, 176), (160,  20, 100), (152,  34,  32), (120,  60,   0),
        ( 84,  90,   0), ( 40, 114,   0), (  8, 124,   0), (  0, 118,  40),
        (  0, 102, 120), (  0,   0,   0), (  0,   0,   0), (  0,   0,   0),
        (236, 238, 236), ( 76, 154, 236), (120, 124, 236), (176,  98, 236),
        (228,  84, 236), (236,  88, 180), (236, 106, 100), (212, 136,  32),
        (160, 170,   0), (116, 196,   0), ( 76, 208,  32), ( 56, 204, 108),
        ( 56, 180, 204), ( 60,  60,  60), (  0,   0,   0), (  0,   0,   0),
        (236, 238, 236), (168, 204, 236), (188, 188, 236), (212, 178, 236),
        (236, 174, 236), (236, 174, 212), (236, 180, 176), (228, 196, 144),
        (204, 210, 120), (180, 222, 120), (168, 226, 144), (152, 226, 180),
        (160, 214, 228), (160, 162, 160), (  0,   0,   0), (  0,   0,   0),
    ];

    private static readonly (byte R, byte G, byte B)[] smoothBase =
    [
        (106, 109, 106), (  0,  19, 128), ( 30,   0, 138), ( 57,   0, 122),
        ( 85,   0,  86), ( 90,   0,  24), ( 79,  16,   0), ( 61,  28,   0),
        ( 37,  50,   0), (  0,  61,   0), (  0,  64,   0), (  0,  57,  36),
        (  0,  46,  85), (  0,   0,   0), (  0,   0,   0), (  0,   0,   0),
        (185, 188, 185), ( 24,  80, 199), ( 75,  48, 227), (115,  34, 214),
        (149,  31, 169), (157,  40,  92), (152,  55,   0), (127,  76,   0),
        ( 94,  99,   0), ( 34, 119,   0), (  2, 126,   2), (  0, 118,  69),
        (  0, 110, 138), (  0,   0,   0), (  0,   0,   0), (  0,   0,   0),
        (255, 255, 255), (104, 166, 255), (140, 156, 255), (181, 134, 255),
        (217, 117, 253), (227, 119, 185), (229, 141, 104), (212, 157,  41),
        (179, 175,  12), (123, 194,  17), ( 85, 202,  71), ( 70, 203, 129),
        ( 71, 193, 197), ( 74,  74,  74), (  0,   0,   0), (  0,   0,   0),
        (255, 255, 255), (204, 234, 255), (221, 222, 255), (236, 218, 255),
        (248, 215, 254), (252, 214, 245), (253, 219, 207), (249, 231, 181),
        (241, 240, 170), (218, 250, 169), (187, 253, 188), (174, 251, 231),
        (176, 244, 246), (176, 176, 176), (  0,   0,   0), (  0,   0,   0),
    ];

    private static readonly (byte R, byte G, byte B)[] sharpBase =
    [
        ( 88,  88,  88), (  0,  35, 140), (  0,  19, 155), ( 45,   5, 133),
        ( 93,   0,  82), (122,   0,  23), (122,   8,   0), ( 95,  24,   0),
        ( 53,  42,   0), (  9,  57,   0), (  0,  63,   0), (  0,  60,  34),
        (  0,  50,  93), (  0,   0,   0), (  0,   0,   0), (  0,   0,   0),
        (161, 161, 161), (  0,  83, 238), ( 21,  60, 254), ( 96,  40, 228),
        (169,  29, 152), (212,  30,  65), (210,  44,   0), (170,  68,   0),
        (108,  94,   0), ( 45, 115,   0), (  0, 125,   6), (  0, 120,  82),
        (  0, 105, 169), (  0,   0,   0), (  0,   0,   0), (  0,   0,   0),
        (255, 255, 255), ( 31, 156, 255), ( 83, 131, 255), (152, 107, 255),
        (228,  92, 255), (255,  91, 179), (255, 106,  96), (255, 134,  15),
        (217, 167,   0), (154, 195,   0), ( 87, 211,  45), ( 42, 206, 130),
        ( 35, 189, 220), ( 60,  60,  60), (  0,   0,   0), (  0,   0,   0),
        (255, 255, 255), (166, 216, 255), (190, 204, 255), (218, 194, 255),
        (246, 188, 255), (255, 188, 226), (255, 196, 188), (255, 209, 154),
        (243, 224, 138), (214, 236, 138), (186, 243, 166), (166, 241, 204),
        (163, 233, 242), (168, 168, 168), (  0,   0,   0), (  0,   0,   0),
    ];

    private static readonly byte[] smoothRgb = BuildWithEmphasis(smoothBase);
    private static readonly byte[] sharpRgb = BuildWithEmphasis(sharpBase);
    private static readonly byte[] grayscaleRgb = BuildGrayscale(compositeBase);
    public static readonly byte[] Rgb = BuildWithEmphasis(compositeBase);

    private static readonly uint[] smoothRgba = BuildRgba(smoothRgb);
    private static readonly uint[] sharpRgba = BuildRgba(sharpRgb);
    private static readonly uint[] grayscaleRgba = BuildRgba(grayscaleRgb);
    public static readonly uint[] Rgba = BuildRgba(Rgb);

    public static byte[] GetRgb(NesPalettePreset preset) => preset switch
    {
        NesPalettePreset.Smooth => smoothRgb,
        NesPalettePreset.Sharp => sharpRgb,
        NesPalettePreset.Grayscale => grayscaleRgb,
        _ => Rgb,
    };

    public static uint[] GetRgba(NesPalettePreset preset) => preset switch
    {
        NesPalettePreset.Smooth => smoothRgba,
        NesPalettePreset.Sharp => sharpRgba,
        NesPalettePreset.Grayscale => grayscaleRgba,
        _ => Rgba,
    };

    private static byte[] BuildGrayscale(ReadOnlySpan<(byte R, byte G, byte B)> source)
    {
        Span<(byte R, byte G, byte B)> gray = stackalloc (byte, byte, byte)[64];

        for (int i = 0; i < 64; i++)
        {
            var (r, g, b) = source[i];
            byte y = (byte)Math.Clamp(Math.Round(0.299 * r + 0.587 * g + 0.114 * b), 0, 255);
            gray[i] = (y, y, y);
        }

        return BuildWithEmphasis(gray);
    }

    private static byte[] BuildWithEmphasis(ReadOnlySpan<(byte R, byte G, byte B)> colors)
    {
        var rgb = new byte[8 * 64 * 3];
        const double attenuation = 0.816328;

        for (int emphasis = 0; emphasis < 8; emphasis++)
        {
            bool emphasizeRed = (emphasis & 1) != 0;
            bool emphasizeGreen = (emphasis & 2) != 0;
            bool emphasizeBlue = (emphasis & 4) != 0;

            for (int colorIndex = 0; colorIndex < 64; colorIndex++)
            {
                var (r, g, b) = colors[colorIndex];
                double rf = r;
                double gf = g;
                double bf = b;

                if (emphasizeRed)
                {
                    gf *= attenuation;
                    bf *= attenuation;
                }

                if (emphasizeGreen)
                {
                    rf *= attenuation;
                    bf *= attenuation;
                }

                if (emphasizeBlue)
                {
                    rf *= attenuation;
                    gf *= attenuation;
                }

                int idx = (emphasis * 64 + colorIndex) * 3;
                rgb[idx + 0] = (byte)Math.Clamp(rf, 0, 255);
                rgb[idx + 1] = (byte)Math.Clamp(gf, 0, 255);
                rgb[idx + 2] = (byte)Math.Clamp(bf, 0, 255);
            }
        }

        return rgb;
    }

    private static uint[] BuildRgba(byte[] rgb)
    {
        var rgba = new uint[8 * 64];
        Span<byte> px = stackalloc byte[4];
        px[3] = 0xFF;

        for (int i = 0; i < rgba.Length; i++)
        {
            int src = i * 3;
            px[0] = rgb[src + 0];
            px[1] = rgb[src + 1];
            px[2] = rgb[src + 2];
            rgba[i] = MemoryMarshal.Read<uint>(px);
        }

        return rgba;
    }
}
