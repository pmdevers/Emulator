using Emulator.System._8088;

namespace Emulator.Display;

/// <summary>
/// Lightweight one-instruction disassembler for display purposes.
/// Reads bytes directly from the bus without advancing any CPU state.
/// </summary>
public class SimpleDisassembler(IBus bus)
{
    private readonly IBus _bus = bus;

    /// <summary>
    /// Decodes a single instruction at the given physical address and returns
    /// its mnemonic string plus the number of bytes consumed.
    /// </summary>
    public string Decode(ushort segment, ushort offset, out int length)
    {
        uint addr = InstructionDecoder.CalculatePhysicalAddress(segment, offset);
        return Decode(addr, out length);
    }

    public string Decode(uint addr, out int length)
    {
        int start = (int)addr;
        int pos = start;

        // Handle segment override prefixes
        string segPrefix = "";
        byte first = Read(ref pos);
        while (first is 0x26 or 0x2E or 0x36 or 0x3E)
        {
            segPrefix = first switch
            {
                0x26 => "ES:",
                0x2E => "CS:",
                0x36 => "SS:",
                0x3E => "DS:",
                _ => ""
            };
            first = Read(ref pos);
        }

        string mnemonic = DecodeOpcode(first, ref pos, segPrefix);
        length = pos - start;
        return mnemonic;
    }

    private string DecodeOpcode(byte op, ref int pos, string seg)
    {
        return op switch
        {
            // ADD
            0x00 => $"ADD {ModRM8(ref pos, seg)}, r8",
            0x01 => $"ADD {ModRM16(ref pos, seg)}, r16",
            0x02 => Rm8ToReg8("ADD", ref pos, seg),
            0x03 => $"ADD r16, {ModRM16(ref pos, seg)}",
            0x04 => $"ADD AL, {Read(ref pos):X2}h",
            0x05 => $"ADD AX, {ReadWord(ref pos):X4}h",
            // OR
            0x08 => $"OR  {ModRM8(ref pos, seg)}, r8",
            0x09 => $"OR  {ModRM16(ref pos, seg)}, r16",
            0x0A => $"OR  r8, {ModRM8(ref pos, seg)}",
            0x0B => $"OR  r16, {ModRM16(ref pos, seg)}",
            0x0C => $"OR  AL, {Read(ref pos):X2}h",
            0x0D => $"OR  AX, {ReadWord(ref pos):X4}h",
            // ADC
            0x10 => $"ADC {ModRM8(ref pos, seg)}, r8",
            0x11 => $"ADC {ModRM16(ref pos, seg)}, r16",
            0x14 => $"ADC AL, {Read(ref pos):X2}h",
            0x15 => $"ADC AX, {ReadWord(ref pos):X4}h",
            // SBB
            0x18 => $"SBB {ModRM8(ref pos, seg)}, r8",
            0x19 => $"SBB {ModRM16(ref pos, seg)}, r16",
            0x1C => $"SBB AL, {Read(ref pos):X2}h",
            0x1D => $"SBB AX, {ReadWord(ref pos):X4}h",
            // AND
            0x20 => $"AND {ModRM8(ref pos, seg)}, r8",
            0x21 => $"AND {ModRM16(ref pos, seg)}, r16",
            0x24 => $"AND AL, {Read(ref pos):X2}h",
            0x25 => $"AND AX, {ReadWord(ref pos):X4}h",
            // SUB
            0x28 => $"SUB {ModRM8(ref pos, seg)}, r8",
            0x29 => $"SUB {ModRM16(ref pos, seg)}, r16",
            0x2C => $"SUB AL, {Read(ref pos):X2}h",
            0x2D => $"SUB AX, {ReadWord(ref pos):X4}h",
            // XOR
            0x30 => $"XOR {ModRM8(ref pos, seg)}, r8",
            0x31 => $"XOR {ModRM16(ref pos, seg)}, r16",
            0x34 => $"XOR AL, {Read(ref pos):X2}h",
            0x35 => $"XOR AX, {ReadWord(ref pos):X4}h",
            // CMP
            0x38 => $"CMP {ModRM8(ref pos, seg)}, r8",
            0x39 => $"CMP {ModRM16(ref pos, seg)}, r16",
            0x3C => $"CMP AL, {Read(ref pos):X2}h",
            0x3D => $"CMP AX, {ReadWord(ref pos):X4}h",
            // INC / DEC short
            >= 0x40 and <= 0x47 => $"INC {Reg16Name(op - 0x40)}",
            >= 0x48 and <= 0x4F => $"DEC {Reg16Name(op - 0x48)}",
            // PUSH / POP short
            >= 0x50 and <= 0x57 => $"PUSH {Reg16Name(op - 0x50)}",
            >= 0x58 and <= 0x5F => $"POP  {Reg16Name(op - 0x58)}",
            // Jcc short
            0x70 => JccShort("JO",  ref pos),
            0x71 => JccShort("JNO", ref pos),
            0x72 => JccShort("JB",  ref pos),
            0x73 => JccShort("JAE", ref pos),
            0x74 => JccShort("JE",  ref pos),
            0x75 => JccShort("JNE", ref pos),
            0x76 => JccShort("JBE", ref pos),
            0x77 => JccShort("JA",  ref pos),
            0x78 => JccShort("JS",  ref pos),
            0x79 => JccShort("JNS", ref pos),
            0x7A => JccShort("JP",  ref pos),
            0x7B => JccShort("JNP", ref pos),
            0x7C => JccShort("JL",  ref pos),
            0x7D => JccShort("JGE", ref pos),
            0x7E => JccShort("JLE", ref pos),
            0x7F => JccShort("JG",  ref pos),
            // Group1 immediate
            0x80 => Group1Imm8(ref pos, seg),
            0x81 => Group1Imm16(ref pos, seg),
            0x83 => Group1Imm8Ext(ref pos, seg),
            // TEST
            0x84 => $"TEST {ModRM8(ref pos, seg)}, r8",
            0x85 => $"TEST {ModRM16(ref pos, seg)}, r16",
            // MOV r/m, r
            0x88 => $"MOV {ModRM8(ref pos, seg)}, r8",
            0x89 => $"MOV {ModRM16(ref pos, seg)}, r16",
            0x8A => $"MOV r8, {ModRM8(ref pos, seg)}",
            0x8B => $"MOV r16, {ModRM16(ref pos, seg)}",
            // MOV seg
            0x8C => $"MOV {ModRM16(ref pos, seg)}, Sreg",
            0x8E => $"MOV Sreg, {ModRM16(ref pos, seg)}",
            // NOP
            0x90 => "NOP",
            // MOV AL/AX, mem
            0xA0 => $"MOV AL, [{ReadWord(ref pos):X4}h]",
            0xA1 => $"MOV AX, [{ReadWord(ref pos):X4}h]",
            0xA2 => $"MOV [{ReadWord(ref pos):X4}h], AL",
            0xA3 => $"MOV [{ReadWord(ref pos):X4}h], AX",
            // String ops
            0xA4 => "MOVSB",
            0xA5 => "MOVSW",
            0xA6 => "CMPSB",
            0xA7 => "CMPSW",
            0xA8 => $"TEST AL, {Read(ref pos):X2}h",
            0xA9 => $"TEST AX, {ReadWord(ref pos):X4}h",
            0xAA => "STOSB",
            0xAB => "STOSW",
            0xAC => "LODSB",
            0xAD => "LODSW",
            0xAE => "SCASB",
            0xAF => "SCASW",
            // MOV reg8, imm8
            >= 0xB0 and <= 0xB7 => $"MOV {Reg8Name(op - 0xB0)}, {Read(ref pos):X2}h",
            // MOV reg16, imm16
            >= 0xB8 and <= 0xBF => $"MOV {Reg16Name(op - 0xB8)}, {ReadWord(ref pos):X4}h",
            // RET
            0xC2 => $"RET {ReadWord(ref pos):X4}h",
            0xC3 => "RET",
            // MOV r/m, imm
            0xC6 => MovImm8(ref pos, seg),
            0xC7 => MovImm16(ref pos, seg),
            // IRET
            0xCF => "IRET",
            // Shift group
            0xD0 => $"SHF8  {ModRM8(ref pos, seg)}, 1",
            0xD1 => $"SHF16 {ModRM16(ref pos, seg)}, 1",
            0xD2 => $"SHF8  {ModRM8(ref pos, seg)}, CL",
            0xD3 => $"SHF16 {ModRM16(ref pos, seg)}, CL",
            // IN / OUT
            0xE4 => $"IN  AL, {Read(ref pos):X2}h",
            0xE5 => $"IN  AX, {Read(ref pos):X2}h",
            0xE6 => $"OUT {Read(ref pos):X2}h, AL",
            0xE7 => $"OUT {Read(ref pos):X2}h, AX",
            0xEC => "IN  AL, DX",
            0xED => "IN  AX, DX",
            0xEE => "OUT DX, AL",
            0xEF => "OUT DX, AX",
            // CALL / JMP
            0xE8 => JmpNear("CALL", ref pos),
            0xE9 => JmpNear("JMP",  ref pos),
            0xEA => JmpFar(ref pos),
            0xEB => JmpShort("JMP", ref pos),
            // LOOP / JCXZ
            0xE0 => JmpShort("LOOPNZ", ref pos),
            0xE1 => JmpShort("LOOPZ",  ref pos),
            0xE2 => JmpShort("LOOP",   ref pos),
            0xE3 => JmpShort("JCXZ",   ref pos),
            // INT
            0xCC => "INT 3",
            0xCD => $"INT {Read(ref pos):X2}h",
            0xCE => "INTO",
            // Flags
            0xF4 => "HLT",
            0xF8 => "CLC",
            0xF9 => "STC",
            0xFA => "CLI",
            0xFB => "STI",
            0xFC => "CLD",
            0xFD => "STD",
            // Group3 / Group4 / Group5
            0xF6 => Group3B(ref pos, seg),
            0xF7 => Group3W(ref pos, seg),
            0xFE => Group4(ref pos, seg),
            0xFF => Group5(ref pos, seg),
            _ => $"DB  {op:X2}h"
        };
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private byte Read(ref int pos) => _bus.ReadByte((uint)pos++);

    private ushort ReadWord(ref int pos)
    {
        byte lo = Read(ref pos);
        byte hi = Read(ref pos);
        return (ushort)(lo | (hi << 8));
    }

    private string ModRM8(ref int pos, string seg)
    {
        byte b = Read(ref pos);
        return DecodeModRM(b, ref pos, seg, is16: false);
    }

    private string ModRM16(ref int pos, string seg)
    {
        byte b = Read(ref pos);
        return DecodeModRM(b, ref pos, seg, is16: true);
    }

    private string DecodeModRM(byte b, ref int pos, string seg, bool is16)
    {
        int mod = (b >> 6) & 3;
        int rm  = b & 7;

        if (mod == 3)
            return is16 ? Reg16Name(rm) : Reg8Name(rm);

        string ea = rm switch
        {
            0 => "BX+SI",
            1 => "BX+DI",
            2 => "BP+SI",
            3 => "BP+DI",
            4 => "SI",
            5 => "DI",
            6 => mod == 0 ? $"{ReadWord(ref pos):X4}h" : "BP",
            7 => "BX",
            _ => "?"
        };

        string disp = "";
        if (mod == 1) disp = $"+{(sbyte)Read(ref pos):X2}h";
        else if (mod == 2) disp = $"+{ReadWord(ref pos):X4}h";
        else if (mod == 0 && rm == 6) disp = ""; // direct address already consumed above

        return $"[{seg}{ea}{disp}]";
    }

    private string JccShort(string name, ref int pos) { sbyte rel = (sbyte)Read(ref pos); return $"{name} {(uint)(pos + rel):X4}h"; }
    private string JmpNear(string name, ref int pos) { short rel = (short)ReadWord(ref pos); return $"{name} {(uint)(pos + rel):X4}h"; }
    private string JmpShort(string name, ref int pos) { sbyte rel = (sbyte)Read(ref pos); return $"{name} {(uint)(pos + rel):X4}h"; }
    private string JmpFar(ref int pos) { ushort off = ReadWord(ref pos); ushort seg = ReadWord(ref pos); return $"JMP FAR {seg:X4}:{off:X4}"; }

    private string Rm8ToReg8(string op, ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string src = DecodeModRM(modrm, ref pos, seg, is16: false);
        string dst = Reg8Name((modrm >> 3) & 7);
        return $"{op} {dst}, {src}";
    }

    private string Group1Imm8(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: false);
        byte imm = Read(ref pos);
        string op = ((modrm >> 3) & 7) switch { 0 => "ADD", 1 => "OR", 2 => "ADC", 3 => "SBB", 4 => "AND", 5 => "SUB", 6 => "XOR", 7 => "CMP", _ => "???" };
        return $"{op} {dst}, {imm:X2}h";
    }

    private string Group1Imm16(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: true);
        ushort imm = ReadWord(ref pos);
        string op = ((modrm >> 3) & 7) switch { 0 => "ADD", 1 => "OR", 2 => "ADC", 3 => "SBB", 4 => "AND", 5 => "SUB", 6 => "XOR", 7 => "CMP", _ => "???" };
        return $"{op} {dst}, {imm:X4}h";
    }

    private string Group1Imm8Ext(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: true);
        sbyte imm = (sbyte)Read(ref pos);
        string op = ((modrm >> 3) & 7) switch { 0 => "ADD", 1 => "OR", 2 => "ADC", 3 => "SBB", 4 => "AND", 5 => "SUB", 6 => "XOR", 7 => "CMP", _ => "???" };
        return $"{op} {dst}, {imm:+0;-0}";
    }

    private string MovImm8(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: false);
        byte imm = Read(ref pos);
        return $"MOV {dst}, {imm:X2}h";
    }

    private string MovImm16(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: true);
        ushort imm = ReadWord(ref pos);
        return $"MOV {dst}, {imm:X4}h";
    }

    private string Group3B(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: false);
        return ((modrm >> 3) & 7) switch { 0 or 1 => $"TEST {dst}, {Read(ref pos):X2}h", 2 => $"NOT {dst}", 3 => $"NEG {dst}", 4 => $"MUL {dst}", 5 => $"IMUL {dst}", 6 => $"DIV {dst}", 7 => $"IDIV {dst}", _ => "???" };
    }

    private string Group3W(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: true);
        return ((modrm >> 3) & 7) switch { 0 or 1 => $"TEST {dst}, {ReadWord(ref pos):X4}h", 2 => $"NOT {dst}", 3 => $"NEG {dst}", 4 => $"MUL {dst}", 5 => $"IMUL {dst}", 6 => $"DIV {dst}", 7 => $"IDIV {dst}", _ => "???" };
    }

    private string Group4(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: false);
        return ((modrm >> 3) & 7) switch { 0 => $"INC {dst}", 1 => $"DEC {dst}", _ => "???" };
    }

    private string Group5(ref int pos, string seg)
    {
        byte modrm = Read(ref pos);
        string dst = DecodeModRM(modrm, ref pos, seg, is16: true);
        return ((modrm >> 3) & 7) switch { 0 => $"INC {dst}", 1 => $"DEC {dst}", 2 => $"CALL {dst}", 3 => $"CALL FAR {dst}", 4 => $"JMP {dst}", 5 => $"JMP FAR {dst}", 6 => $"PUSH {dst}", _ => "???" };
    }

    private static string Reg8Name(int r) => r switch { 0 => "AL", 1 => "CL", 2 => "DL", 3 => "BL", 4 => "AH", 5 => "CH", 6 => "DH", 7 => "BH", _ => "??" };
    private static string Reg16Name(int r) => r switch { 0 => "AX", 1 => "CX", 2 => "DX", 3 => "BX", 4 => "SP", 5 => "BP", 6 => "SI", 7 => "DI", _ => "??" };
}
