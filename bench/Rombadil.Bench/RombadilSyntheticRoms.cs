namespace Rombadil;

internal static class RombadilSyntheticRoms
{
    public static byte[] BuildCpuLoopRom() => BuildNrom(
        """
        .segment "Code"
        reset:
            sei
            cld
            ldx #$FF
            txs
            lda #$00
            sta $2000
            sta $2001
            ldx #$00
        init:
            txa
            eor #$A5
            sta $00,x
            inx
            bne init
        main:
            ldx #$00
            lda #$13
        loop:
            adc $00,x
            eor $00,x
            ror
            sta $00,x
            jsr mix
            inx
            bne loop
            jmp main
        mix:
            clc
            adc #$07
            eor #$5A
            rts
        nmi:
            rti
        .segment "Vectors"
            .word nmi
            .word reset
            .word nmi
        """);

    public static byte[] BuildPpuApuStressRom() => BuildNrom(
        """
        .segment "Code"
        reset:
            sei
            cld
            ldx #$FF
            txs
            lda #$00
            sta $2000
            sta $2001
        vbl1:
            bit $2002
            bpl vbl1
        vbl2:
            bit $2002
            bpl vbl2
            lda #$3F
            sta $2006
            lda #$00
            sta $2006
            ldx #$00
        pal:
            txa
            ora #$10
            and #$3F
            sta $2007
            inx
            cpx #$20
            bne pal
            lda #$20
            sta $2006
            lda #$00
            sta $2006
            ldy #$04
            ldx #$00
        nt:
            txa
            and #$07
            sta $2007
            inx
            bne nt
            dey
            bne nt
            ldx #$00
        oam:
            txa
            and #$3C
            asl
            adc #$20
            sta $0200,x
            inx
            lda #$01
            sta $0200,x
            inx
            txa
            and #$03
            sta $0200,x
            inx
            txa
            sta $0200,x
            inx
            bne oam
            lda #$0F
            sta $4015
            lda #$BF
            sta $4000
            lda #$55
            sta $4002
            lda #$08
            sta $4003
            lda #$7F
            sta $4004
            lda #$88
            sta $4006
            lda #$08
            sta $4007
            lda #$FF
            sta $4008
            lda #$44
            sta $400A
            lda #$08
            sta $400B
            lda #$38
            sta $400C
            lda #$05
            sta $400E
            lda #$08
            sta $400F
            lda #$00
            sta $10
            lda #$80
            sta $2000
            lda #$1E
            sta $2001
        forever:
            inc $11
            lda $11
            eor $10
            sta $12
            jmp forever
        nmi:
            pha
            txa
            pha
            lda #$00
            sta $2003
            lda #$02
            sta $4014
            inc $10
            lda $10
            sta $2005
            lda #$00
            sta $2005
            ldx #$00
        move:
            inc $0203,x
            inx
            inx
            inx
            inx
            bne move
            pla
            tax
            pla
            rti
        .segment "Vectors"
            .word nmi
            .word reset
            .word nmi
        """);

    private static byte[] BuildNrom(string code)
    {
        List<AssemblerSegment> segments =
        [
            new("Header", 0x0000, 0x0010),
            new("Code", 0x8000, 0x7FFA),
            new("Vectors", 0xFFFA, 0x0006),
            new("Chars", 0x0000, 0x2000),
        ];
        string full = """
            .segment "Header"
                .byte $4E, $45, $53, $1A, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
            """ + "\n" + code;
        byte[] assembled = new Assembler6502(segments).Assemble(full.Split('\n'));
        var rom = new byte[16 + 0x8000 + 0x2000];
        assembled.AsSpan(0, Math.Min(assembled.Length, 16 + 0x8000)).CopyTo(rom);
        int chrOffset = 16 + 0x8000;

        for (int i = 0; i < 0x2000; i++)
            rom[chrOffset + i] = (byte)(((i * 37) ^ (i >> 3)) & 0xFF);

        return rom;
    }
}
