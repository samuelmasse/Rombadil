namespace Rombadil;

internal struct NesMmc5State
{
    public byte PrgMode;
    public byte ChrMode;
    public byte ChrUpper;
    public byte PrgRamBank;
    public byte PrgRamProtect1;
    public byte PrgRamProtect2;
    public byte NtMapping;
    public byte FillTile;
    public byte FillAttr;
    public bool ChrIoUsesBankB;
    public bool Sprite8x16;
    public bool SubstitutionsEnabled;
    public int ScanlineCounter;
    public byte ScanlineTarget;
    public bool IrqEnable;
    public bool IrqInternalPending;
    public bool InFrame;
    public byte ExRamMode;
    public byte MulA;
    public byte MulB;
    public int PrgMask;
    public int ChrMask;

    public readonly void SaveState(BinaryWriter writer, byte[] exRam, byte[] prgBank, int[] chrBankA, int[] chrBankB)
    {
        writer.Write(exRam);
        writer.Write(PrgMode);
        writer.Write(ChrMode);
        writer.Write(prgBank);

        for (int i = 0; i < chrBankA.Length; i++)
            writer.Write(chrBankA[i]);

        for (int i = 0; i < chrBankB.Length; i++)
            writer.Write(chrBankB[i]);

        writer.Write(ChrUpper);
        writer.Write(PrgRamBank);
        writer.Write(PrgRamProtect1);
        writer.Write(PrgRamProtect2);
        writer.Write(NtMapping);
        writer.Write(FillTile);
        writer.Write(FillAttr);
        writer.Write(ChrIoUsesBankB);
        writer.Write(Sprite8x16);
        writer.Write(SubstitutionsEnabled);
        writer.Write(ScanlineCounter);
        writer.Write(ScanlineTarget);
        writer.Write(IrqEnable);
        writer.Write(IrqInternalPending);
        writer.Write(InFrame);
        writer.Write(ExRamMode);
        writer.Write(MulA);
        writer.Write(MulB);
    }

    public void LoadState(BinaryReader reader, byte[] exRam, byte[] prgBank, int[] chrBankA, int[] chrBankB)
    {
        reader.ReadExactly(exRam);
        PrgMode = reader.ReadByte();
        ChrMode = reader.ReadByte();
        reader.ReadExactly(prgBank);

        for (int i = 0; i < chrBankA.Length; i++)
            chrBankA[i] = reader.ReadInt32();

        for (int i = 0; i < chrBankB.Length; i++)
            chrBankB[i] = reader.ReadInt32();

        ChrUpper = reader.ReadByte();
        PrgRamBank = reader.ReadByte();
        PrgRamProtect1 = reader.ReadByte();
        PrgRamProtect2 = reader.ReadByte();
        NtMapping = reader.ReadByte();
        FillTile = reader.ReadByte();
        FillAttr = reader.ReadByte();
        ChrIoUsesBankB = reader.ReadBoolean();
        Sprite8x16 = reader.ReadBoolean();
        SubstitutionsEnabled = reader.ReadBoolean();
        ScanlineCounter = reader.ReadInt32();
        ScanlineTarget = reader.ReadByte();
        IrqEnable = reader.ReadBoolean();
        IrqInternalPending = reader.ReadBoolean();
        InFrame = reader.ReadBoolean();
        ExRamMode = reader.ReadByte();
        MulA = reader.ReadByte();
        MulB = reader.ReadByte();
    }
}
