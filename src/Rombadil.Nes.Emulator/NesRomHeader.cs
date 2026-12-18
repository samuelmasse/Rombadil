namespace Rombadil;

/// <summary>Validated iNES / NES 2.0 cartridge header metadata.</summary>
public readonly struct NesRomHeader
{
    public const int HeaderLength = 16;
    public const int TrainerLength = 0x200;
    private const int PrgUnitBytes = 0x4000;
    private const int ChrUnitBytes = 0x2000;
    private const int MaxExponentShift = 26;

    private readonly int prgRomBytes;
    private readonly int chrRomBytes;
    private readonly int mapperNumber;
    private readonly byte submapper;
    private readonly int prgRamSize;
    private readonly int prgNvRamSize;
    private readonly int chrRamSize;
    private readonly int chrNvRamSize;
    private readonly byte flags;
    private readonly NesRegion region;

    public int PrgRomBytes => prgRomBytes;
    public int ChrRomBytes => chrRomBytes;
    public int PrgRomBanks => prgRomBytes / PrgUnitBytes;
    public int ChrRomBanks => chrRomBytes / ChrUnitBytes;
    public int MapperNumber => mapperNumber;
    public byte Submapper => submapper;
    public int PrgRamSize => prgRamSize;
    public int PrgNvRamSize => prgNvRamSize;
    public int ChrRamSize => chrRamSize;
    public int ChrNvRamSize => chrNvRamSize;
    public bool VerticalMirroring => (flags & 0b0000_0001) != 0;
    public bool HasBattery => (flags & 0b0000_0010) != 0;
    public bool HasTrainer => (flags & 0b0000_0100) != 0;
    public bool FourScreen => (flags & 0b0000_1000) != 0;
    public bool IsNes20 => (flags & 0b0001_0000) != 0;
    public NesRegion Region => region;
    public int PrgStartOffset => HeaderLength + (HasTrainer ? TrainerLength : 0);
    public int MinimumRomLength => PrgStartOffset + prgRomBytes + chrRomBytes;

    private NesRomHeader(
        int prgRomBytes,
        int chrRomBytes,
        int mapperNumber,
        byte submapper,
        int prgRamSize,
        int prgNvRamSize,
        int chrRamSize,
        int chrNvRamSize,
        byte flags,
        NesRegion region)
    {
        this.prgRomBytes = prgRomBytes;
        this.chrRomBytes = chrRomBytes;
        this.mapperNumber = mapperNumber;
        this.submapper = submapper;
        this.prgRamSize = prgRamSize;
        this.prgNvRamSize = prgNvRamSize;
        this.chrRamSize = chrRamSize;
        this.chrNvRamSize = chrNvRamSize;
        this.flags = flags;
        this.region = region;
    }

    public static NesRomHeader Parse(ReadOnlySpan<byte> rom)
    {
        if (!TryParse(rom, out var header, out var error))
            throw new InvalidDataException(error);

        return header;
    }

    public static bool TryParse(ReadOnlySpan<byte> rom, out NesRomHeader header, [NotNullWhen(false)] out string? error)
    {
        header = default;

        if (rom.Length < HeaderLength)
        {
            error = $"File is too small to be a valid NES ROM ({rom.Length} bytes; expected at least {HeaderLength}).";
            return false;
        }

        if (rom[0] != (byte)'N' || rom[1] != (byte)'E' || rom[2] != (byte)'S' || rom[3] != 0x1A)
        {
            error = "File is not a valid iNES or NES 2.0 ROM (missing NES header signature).";
            return false;
        }

        byte prgLsb = rom[4];
        byte chrLsb = rom[5];
        byte flags6 = rom[6];
        byte flags7 = rom[7];
        byte flags8 = rom[8];
        byte flags9 = rom[9];
        byte flags10 = rom[10];
        byte flags11 = rom[11];
        byte flags12 = rom[12];
        bool isNes20 = (flags7 & 0b0000_1100) == 0b0000_1000;

        int prgBytes = isNes20 ? DecodeNes20RomSize(prgLsb, flags9 & 0x0F, PrgUnitBytes) : prgLsb * PrgUnitBytes;
        int chrBytes = isNes20 ? DecodeNes20RomSize(chrLsb, flags9 >> 4, ChrUnitBytes) : chrLsb * ChrUnitBytes;

        if (prgBytes <= 0)
        {
            error = "ROM header specifies an invalid or empty PRG ROM size.";
            return false;
        }

        if (chrBytes < 0)
        {
            error = "ROM header specifies an invalid CHR ROM size.";
            return false;
        }

        bool hasTrainer = (flags6 & 0b0000_0100) != 0;
        long requiredBytes = (long)HeaderLength + (hasTrainer ? TrainerLength : 0) + prgBytes + chrBytes;

        if (rom.Length < requiredBytes)
        {
            error = $"ROM file is truncated ({rom.Length:N0} bytes; header requires at least {requiredBytes:N0} bytes).";
            return false;
        }

        int mapper = (flags7 & 0xF0) | (flags6 >> 4) | (isNes20 ? (flags8 & 0x0F) << 8 : 0);
        byte submapper = isNes20 ? (byte)(flags8 >> 4) : (byte)0;
        bool hasBattery = (flags6 & 0b0000_0010) != 0;
        int inesPrgRam = Math.Max(1, (int)flags8) * 0x2000;
        int prgRam = isNes20 ? DecodeNes20RamSize(flags10 & 0x0F) : (hasBattery ? 0 : inesPrgRam);
        int prgNvRam = isNes20 ? DecodeNes20RamSize((flags10 >> 4) & 0x0F) : (hasBattery ? inesPrgRam : 0);
        int chrRam = isNes20 ? DecodeNes20RamSize(flags11 & 0x0F) : chrBytes == 0 ? 0x2000 : 0;
        int chrNvRam = isNes20 ? DecodeNes20RamSize((flags11 >> 4) & 0x0F) : 0;
        byte packedFlags = (byte)((flags6 & 0b0000_1111) | (isNes20 ? 0b0001_0000 : 0));
        NesRegion romRegion = DecodeRegion(isNes20, flags9, flags12);

        header = new(prgBytes, chrBytes, mapper, submapper, prgRam, prgNvRam, chrRam, chrNvRam, packedFlags, romRegion);
        error = null;
        return true;
    }

    private static NesRegion DecodeRegion(bool isNes20, byte flags9, byte flags12)
    {
        if (isNes20)
            return (flags12 & 0b0000_0011) == 1 ? NesRegion.Pal : NesRegion.Ntsc;

        return (flags9 & 0b0000_0001) != 0 ? NesRegion.Pal : NesRegion.Ntsc;
    }

    private static int DecodeNes20RomSize(byte lsb, int msb, int unitBytes)
    {
        if (msb < 0x0F)
            return (lsb | (msb << 8)) * unitBytes;

        int exponent = lsb >> 2;

        if (exponent > MaxExponentShift)
            return -1;

        long multiplier = (lsb & 0b0000_0011) * 2L + 1L;
        long bytes = (1L << exponent) * multiplier;
        return bytes > int.MaxValue ? -1 : (int)bytes;
    }

    private static int DecodeNes20RamSize(int shift) => shift == 0 ? 0 : 64 << shift;
}
