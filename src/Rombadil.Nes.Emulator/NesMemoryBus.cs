namespace Rombadil;

public class NesMemoryBus(
    CpuEmulatorState state,
    NesMapper mapper,
    NesPpu ppu,
    NesApu apu,
    NesController controller1,
    NesController controller2) : CpuEmulatorBus
{
    public const int InternalRamSize = 0x800;

    private readonly byte[] ram = new byte[InternalRamSize];

    public ReadOnlySpan<byte> Ram => ram;

    public override byte Peek(ushort addr)
    {
        if (addr < 0x2000)
            return ram[addr & 0x07FF];

        if (addr <= 0x3FFF)
            return ppu.PeekRegister(addr);

        if (addr == 0x4015)
            return apu.PeekStatus();

        if (addr == 0x4016)
            return controller1.Peek();

        if (addr == 0x4017)
            return controller2.Peek();

        if (addr <= 0x401F)
            return 0;

        if (addr <= 0x5FFF)
            return mapper.PeekExpansion(addr);

        if (addr <= 0x7FFF)
            return mapper.PeekPrgRam(addr);

        return mapper.PeekPrgRom(addr);
    }

    public override byte Read(ushort addr)
    {
        if (addr < 0x2000)
            return ram[addr & 0x07FF];

        if (addr <= 0x3FFF)
            return ppu.ReadRegister(addr);

        if (addr == 0x4015)
        {
            CatchUpApu();
            return apu.ReadStatus();
        }

        if (addr == 0x4016)
            return controller1.Read();

        if (addr == 0x4017)
            return controller2.Read();

        if (addr <= 0x401F)
            return 0;

        if (addr <= 0x5FFF)
            return mapper.ReadExpansion(addr);

        if (addr <= 0x7FFF)
            return mapper.ReadPrgRam(addr);

        return mapper.ReadPrgRom(addr);
    }

    public override void Write(ushort addr, byte value)
    {
        if (addr < 0x2000)
        {
            ram[addr & 0x07FF] = value;
            return;
        }

        if (addr <= 0x3FFF)
        {
            ppu.WriteRegister(addr, value);
            return;
        }

        if (addr == 0x4014)
        {
            PerformOamDma(value);
            return;
        }

        if (addr == 0x4016)
        {
            controller1.Write(value);
            controller2.Write(value);
            return;
        }

        if (addr <= 0x4017)
        {
            CatchUpApu();
            apu.WriteRegister(addr, value);
            return;
        }

        if (addr <= 0x401F)
            return;

        if (addr <= 0x5FFF)
        {
            mapper.WriteExpansion(addr, value);
            return;
        }

        if (addr <= 0x7FFF)
        {
            mapper.WritePrgRam(addr, value);
            return;
        }

        mapper.WritePrgRom(addr, value);
    }

    public void SaveState(BinaryWriter writer) => writer.Write(ram);

    public void LoadState(BinaryReader reader) => reader.ReadExactly(ram);

    private void CatchUpApu()
    {
        while (apu.Cycles < state.Cycles)
            apu.Step();
    }

    private void PerformOamDma(byte page)
    {
        ushort baseAddr = (ushort)(page << 8);
        byte start = ppu.OamAddr;

        for (int i = 0; i < 256; i++)
        {
            byte value = Read((ushort)(baseAddr + i));
            ppu.WriteOam((start + i) & 0xFF, value);
        }

        state.Cycles += 513 + (state.Cycles & 1);
    }
}
