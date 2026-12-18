namespace Rombadil;

/// <summary>Validates ROM headers and maps iNES / NES 2.0 mapper numbers to supported names and implementations.</summary>
public static class NesMapperCatalog
{
    public static bool IsSupported(int mapperNumber) => mapperNumber switch
    {
        0 or 1 or 2 or 3 or 4 or 5 or 7 or 9 or 10 or 11 or 23 or 24 or 25 or 26
            or 34 or 66 or 69 or 71 or 148 or 155 => true,
        _ => false,
    };

    public static string GetName(int mapperNumber) => mapperNumber switch
    {
        0 => "NROM",
        1 => "MMC1 (SxROM)",
        2 => "UxROM",
        3 => "CNROM",
        4 => "MMC3 / MMC6 (TxROM)",
        5 => "MMC5 (ExROM)",
        7 => "AxROM",
        9 => "MMC2 (PxROM)",
        10 => "MMC4 (FxROM)",
        11 => "Color Dreams",
        16 => "Bandai FCG",
        18 => "Jaleco SS88006",
        19 => "Namco 163",
        21 => "Konami VRC4a/c",
        22 => "Konami VRC2a",
        23 => "Konami VRC2b/VRC4e/f",
        24 => "Konami VRC6a",
        25 => "Konami VRC2c/VRC4b/d",
        26 => "Konami VRC6b",
        34 => "BNROM / NINA-001",
        64 => "Tengen RAMBO-1",
        66 => "GxROM",
        68 => "Sunsoft-4",
        69 => "Sunsoft FME-7 / 5B",
        71 => "Camerica / Codemasters",
        85 => "Konami VRC7",
        118 => "TxSROM",
        119 => "TQROM",
        148 => "Sachen SA-008-A",
        155 => "MMC1A",
        206 => "DxROM",
        _ => $"Mapper {mapperNumber}",
    };

    public static string FormatUnsupportedMessage(int mapperNumber) =>
        $"Unsupported NES mapper {mapperNumber} ({GetName(mapperNumber)}).";

    public static bool TryValidateRom(ReadOnlySpan<byte> rom, out NesRomHeader header, [NotNullWhen(false)] out string? error)
    {
        if (!NesRomHeader.TryParse(rom, out header, out error))
            return false;

        if (!IsSupported(header.MapperNumber))
        {
            error = FormatUnsupportedMessage(header.MapperNumber);
            return false;
        }

        return true;
    }
}
