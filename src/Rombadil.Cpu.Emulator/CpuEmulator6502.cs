namespace Rombadil;

public class CpuEmulator6502(CpuEmulatorState state, CpuEmulatorBus bus)
{
    private static readonly OpcodeEntry[] opcodeTable = BuildOpcodeTable();

    public void Reset() => Reset(bus.Word(0xFFFC));

    public void Reset(ushort pc)
    {
        state.PC = pc;

        state.AC = 0;
        state.X = 0;
        state.Y = 0;

        state.SR = CpuStatus.Interrupt | CpuStatus.Unused;
        state.SP = 0xFD;

        state.Cycles = 7;
    }

    public void Step()
    {
        byte code = bus.Read(state.PC++);
        ref readonly OpcodeEntry entry = ref opcodeTable[code];

        if (!entry.Valid)
            throw new Exception();

        if (!entry.Illegal)
            StepLegal(in entry);
        else
            StepIllegal(in entry);
    }

    public void Nmi()
    {
        var s = state;
        var p = new CpuEmulatorProcessor(state, bus);
        var b = bus;

        p.PushWord(s.PC);
        p.Push((byte)(s.SR & ~CpuStatus.Break | CpuStatus.Unused));
        s.Interrupt = true;
        s.PC = b.Word(0xFFFA);
        s.Cycles += 7;
    }

    public void Irq()
    {
        if ((state.SR & CpuStatus.Interrupt) != 0)
            return;

        var p = new CpuEmulatorProcessor(state, bus);

        p.PushWord(state.PC);
        p.Push((byte)(state.SR & ~CpuStatus.Break | CpuStatus.Unused));
        state.Interrupt = true;
        state.PC = bus.Word(0xFFFE);
        state.Cycles += 7;
    }

    private void StepLegal(in OpcodeEntry entry)
    {
        ushort addr = ResolveAddress(in entry, out _);
        var exec = new CpuEmulatorExecutor(state, bus, new(state, bus), new(state, bus, addr, entry.Mode));

        switch ((CpuInstruction)entry.Instruction)
        {
            case CpuInstruction.ADC: exec.Adc(); break;
            case CpuInstruction.AND: exec.And(); break;
            case CpuInstruction.ASL: exec.Asl(); break;
            case CpuInstruction.BIT: exec.Bit(); break;
            case CpuInstruction.BPL: exec.Bpl(); break;
            case CpuInstruction.BMI: exec.Bmi(); break;
            case CpuInstruction.BVC: exec.Bvc(); break;
            case CpuInstruction.BVS: exec.Bvs(); break;
            case CpuInstruction.BCC: exec.Bcc(); break;
            case CpuInstruction.BCS: exec.Bcs(); break;
            case CpuInstruction.BNE: exec.Bne(); break;
            case CpuInstruction.BEQ: exec.Beq(); break;
            case CpuInstruction.BRK: exec.Brk(); break;
            case CpuInstruction.CMP: exec.Cmp(); break;
            case CpuInstruction.CPX: exec.Cpx(); break;
            case CpuInstruction.CPY: exec.Cpy(); break;
            case CpuInstruction.DEC: exec.Dec(); break;
            case CpuInstruction.EOR: exec.Eor(); break;
            case CpuInstruction.CLC: exec.Clc(); break;
            case CpuInstruction.SEC: exec.Sec(); break;
            case CpuInstruction.CLI: exec.Cli(); break;
            case CpuInstruction.SEI: exec.Sei(); break;
            case CpuInstruction.CLV: exec.Clv(); break;
            case CpuInstruction.CLD: exec.Cld(); break;
            case CpuInstruction.SED: exec.Sed(); break;
            case CpuInstruction.INC: exec.Inc(); break;
            case CpuInstruction.JMP: exec.Jmp(); break;
            case CpuInstruction.JSR: exec.Jsr(); break;
            case CpuInstruction.LDA: exec.Lda(); break;
            case CpuInstruction.LDX: exec.Ldx(); break;
            case CpuInstruction.LDY: exec.Ldy(); break;
            case CpuInstruction.LSR: exec.Lsr(); break;
            case CpuInstruction.NOP: exec.Nop(); break;
            case CpuInstruction.ORA: exec.Ora(); break;
            case CpuInstruction.TAX: exec.Tax(); break;
            case CpuInstruction.TXA: exec.Txa(); break;
            case CpuInstruction.DEX: exec.Dex(); break;
            case CpuInstruction.INX: exec.Inx(); break;
            case CpuInstruction.TAY: exec.Tay(); break;
            case CpuInstruction.TYA: exec.Tya(); break;
            case CpuInstruction.DEY: exec.Dey(); break;
            case CpuInstruction.INY: exec.Iny(); break;
            case CpuInstruction.ROL: exec.Rol(); break;
            case CpuInstruction.ROR: exec.Ror(); break;
            case CpuInstruction.RTI: exec.Rti(); break;
            case CpuInstruction.RTS: exec.Rts(); break;
            case CpuInstruction.SBC: exec.Sbc(); break;
            case CpuInstruction.STA: exec.Sta(); break;
            case CpuInstruction.TXS: exec.Txs(); break;
            case CpuInstruction.TSX: exec.Tsx(); break;
            case CpuInstruction.PHA: exec.Pha(); break;
            case CpuInstruction.PLA: exec.Pla(); break;
            case CpuInstruction.PHP: exec.Php(); break;
            case CpuInstruction.PLP: exec.Plp(); break;
            case CpuInstruction.STX: exec.Stx(); break;
            case CpuInstruction.STY: exec.Sty(); break;
        }
    }

    private void StepIllegal(in OpcodeEntry entry)
    {
        ushort addr = ResolveAddress(in entry, out ushort baseAddr);
        var exec = new CpuEmulatorIllegalExecutor(state, bus, new(state, bus), new(state, bus, addr, entry.Mode));

        switch ((CpuEmulatorIllegalInstruction)entry.Instruction)
        {
            case CpuEmulatorIllegalInstruction.NOP: exec.Nop(); break;
            case CpuEmulatorIllegalInstruction.LAX: exec.Lax(); break;
            case CpuEmulatorIllegalInstruction.SAX: exec.Sax(); break;
            case CpuEmulatorIllegalInstruction.SBC: exec.Sbc(); break;
            case CpuEmulatorIllegalInstruction.DCP: exec.Dcp(); break;
            case CpuEmulatorIllegalInstruction.ISB: exec.Isb(); break;
            case CpuEmulatorIllegalInstruction.SLO: exec.Slo(); break;
            case CpuEmulatorIllegalInstruction.RLA: exec.Rla(); break;
            case CpuEmulatorIllegalInstruction.SRE: exec.Sre(); break;
            case CpuEmulatorIllegalInstruction.RRA: exec.Rra(); break;
            case CpuEmulatorIllegalInstruction.AAC: exec.Aac(); break;
            case CpuEmulatorIllegalInstruction.ASR: exec.Asr(); break;
            case CpuEmulatorIllegalInstruction.ARR: exec.Arr(); break;
            case CpuEmulatorIllegalInstruction.ATX: exec.Atx(); break;
            case CpuEmulatorIllegalInstruction.AXS: exec.Axs(); break;
            case CpuEmulatorIllegalInstruction.XAA: exec.Xaa(); break;
            case CpuEmulatorIllegalInstruction.LAR: exec.Lar(); break;
            case CpuEmulatorIllegalInstruction.AXA: exec.Axa(baseAddr); break;
            case CpuEmulatorIllegalInstruction.SYA: exec.Sya(baseAddr); break;
            case CpuEmulatorIllegalInstruction.SXA: exec.Sxa(baseAddr); break;
            case CpuEmulatorIllegalInstruction.XAS: exec.Xas(baseAddr); break;
        }
    }

    private ushort ResolveAddress(in OpcodeEntry entry, out ushort baseAddr)
    {
        ushort addr;
        CpuAddressingMode mode = entry.Mode;

        if (mode is CpuAddressingMode.Implied or CpuAddressingMode.Accumulator or CpuAddressingMode.Relative)
        {
            addr = 0;
            baseAddr = 0;
        }
        else
            (addr, baseAddr) = Addr(state.PC, mode);

        state.PC += entry.Size;
        state.Cycles += entry.Cycles;

        if (entry.PagePenalty != 0 && (baseAddr & 0xFF00) != (addr & 0xFF00))
            state.Cycles += entry.PagePenalty;

        return addr;
    }

    public (ushort, ushort) Addr(ushort pc, CpuAddressingMode mode)
    {
        switch (mode)
        {
            case CpuAddressingMode.Immediate:
                return (pc, pc);
            case CpuAddressingMode.ZeroPage:
            {
                byte zp = bus.Read(pc);
                return (zp, zp);
            }
            case CpuAddressingMode.ZeroPageX:
            {
                byte zp = bus.Read(pc);
                return ((byte)(zp + state.X), zp);
            }
            case CpuAddressingMode.ZeroPageY:
            {
                byte zp = bus.Read(pc);
                return ((byte)(zp + state.Y), zp);
            }
            case CpuAddressingMode.Absolute:
            {
                ushort abs = bus.Word(pc);
                return (abs, abs);
            }
            case CpuAddressingMode.AbsoluteX:
            {
                ushort abs = bus.Word(pc);
                return ((ushort)(abs + state.X), abs);
            }
            case CpuAddressingMode.AbsoluteY:
            {
                ushort abs = bus.Word(pc);
                return ((ushort)(abs + state.Y), abs);
            }
            case CpuAddressingMode.Indirect:
            {
                ushort ptr = bus.Word(pc);
                return (bus.WordPageWrap(ptr), ptr);
            }
            case CpuAddressingMode.IndirectX:
            {
                byte zp = bus.Read(pc);
                return (bus.WordZP((byte)(zp + state.X)), zp);
            }
            case CpuAddressingMode.IndirectY:
            {
                byte zp = bus.Read(pc);
                ushort baseAddr = bus.WordZP(zp);
                return ((ushort)(baseAddr + state.Y), baseAddr);
            }
            default:
                return (0, 0);
        }
    }

    private static OpcodeEntry[] BuildOpcodeTable()
    {
        var table = new OpcodeEntry[256];

        for (int code = 0; code < 256; code++)
        {
            if (CpuOpcodeMap.TryDecodeOpcode((CpuOpcode)code, out var decode))
            {
                var (instr, mode) = decode;
                var (cycles, penalty) = CpuEmulatorTimings.Get(instr, mode);
                table[code] = new((byte)instr, mode, (byte)CpuAddressingModeSize.Get(mode), cycles, penalty, false, true);
            }
            else if (CpuEmulatorIllegalOpcodeMap.TryDecodeOpcode((CpuEmulatorIllegalOpcode)code, out var illegal))
            {
                var (instr, mode) = illegal;
                var (cycles, penalty) = CpuEmulatorIllegalTimings.Get(instr, mode);
                table[code] = new((byte)instr, mode, (byte)CpuAddressingModeSize.Get(mode), cycles, penalty, true, true);
            }
        }

        return table;
    }

    private readonly struct OpcodeEntry(
        byte instruction,
        CpuAddressingMode mode,
        byte size,
        byte cycles,
        byte pagePenalty,
        bool illegal,
        bool valid)
    {
        public readonly byte Instruction = instruction;
        public readonly CpuAddressingMode Mode = mode;
        public readonly byte Size = size;
        public readonly byte Cycles = cycles;
        public readonly byte PagePenalty = pagePenalty;
        public readonly bool Illegal = illegal;
        public readonly bool Valid = valid;
    }
}

