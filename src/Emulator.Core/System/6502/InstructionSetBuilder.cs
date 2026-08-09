namespace Emulator.System;

public static class InstructionSetBuilder
{
    public static Dictionary<byte, OpCode> Build()
    {
        Dictionary<byte, OpCode> map = new(256);

        for (int i = 0; i <= 0xFF; i++)
        {
            byte opcode = (byte)i;
            map[opcode] = new Opcode6502(opcode, "KIL", 1, cpu =>
            {
                cpu.Kill();
                return 2;
            });
        }

        map[0x00] = new Opcode6502(0x00, "BRK", 1, cpu =>
        {
            cpu.BRK();
            return 7;
        });

        map[0xEA] = new Opcode6502(0xEA, "NOP", 1, _ => 2);

        map[0x4C] = new Opcode6502(0x4C, "JMP abs", 3, cpu =>
        {
            cpu.Registers.PC.Set(cpu.GetAbsoluteAddress());
            return 3;
        });

        map[0x6C] = new Opcode6502(0x6C, "JMP ind", 3, cpu =>
        {
            cpu.Registers.PC.Set(cpu.GetIndirectAddress());
            return 5;
        });

        map[0x20] = new Opcode6502(0x20, "JSR abs", 3, cpu =>
        {
            cpu.PushWord((ushort)(cpu.Registers.PC + 2));
            cpu.Registers.PC.Set(cpu.GetAbsoluteAddress());
            return 6;
        });

        map[0x60] = new Opcode6502(0x60, "RTS", 1, cpu =>
        {
            cpu.Registers.PC.Set((ushort)(cpu.PullWord() + 1));
            return 6;
        });

        map[0x40] = new Opcode6502(0x40, "RTI", 1, cpu =>
        {
            cpu.ReturnFromInterrupt();
            return 6;
        });

        map[0x58] = new Opcode6502(0x58, "CLI", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.I, false);
            return 2;
        });

        map[0x78] = new Opcode6502(0x78, "SEI", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.I, true);
            return 2;
        });

        map[0x18] = new Opcode6502(0x18, "CLC", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.C, false);
            return 2;
        });

        map[0x38] = new Opcode6502(0x38, "SEC", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.C, true);
            return 2;
        });

        map[0xB8] = new Opcode6502(0xB8, "CLV", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.V, false);
            return 2;
        });

        map[0xD8] = new Opcode6502(0xD8, "CLD", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.D, false);
            return 2;
        });

        map[0xF8] = new Opcode6502(0xF8, "SED", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.D, true);
            return 2;
        });

        map[0xA9] = new Opcode6502(0xA9, "LDA #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 2;
        });

        map[0xA5] = new Opcode6502(0xA5, "LDA zp", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetZeroPageAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 3;
        });

        map[0xB5] = new Opcode6502(0xB5, "LDA zp,X", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetZeroPageXAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 4;
        });

        map[0xAD] = new Opcode6502(0xAD, "LDA abs", 3, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetAbsoluteAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 4;
        });

        map[0xBD] = new Opcode6502(0xBD, "LDA abs,X", 3, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetAbsoluteXAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 4;
        });

        map[0xB9] = new Opcode6502(0xB9, "LDA abs,Y", 3, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetAbsoluteYAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 4;
        });

        map[0xA1] = new Opcode6502(0xA1, "LDA (ind,X)", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetIndexedIndirectXAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 6;
        });

        map[0xB1] = new Opcode6502(0xB1, "LDA (ind),Y", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetIndirectIndexedYAddress());
            cpu.Registers.A = value;
            cpu.SetZeroAndNegative(value);
            return 5;
        });

        map[0xA2] = new Opcode6502(0xA2, "LDX #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            cpu.Registers.X = value;
            cpu.SetZeroAndNegative(value);
            return 2;
        });

        map[0xA0] = new Opcode6502(0xA0, "LDY #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            cpu.Registers.Y = value;
            cpu.SetZeroAndNegative(value);
            return 2;
        });

        map[0x85] = new Opcode6502(0x85, "STA zp", 2, cpu =>
        {
            cpu.WriteByte(cpu.GetZeroPageAddress(), cpu.Registers.A);
            return 3;
        });

        map[0x95] = new Opcode6502(0x95, "STA zp,X", 2, cpu =>
        {
            cpu.WriteByte(cpu.GetZeroPageXAddress(), cpu.Registers.A);
            return 4;
        });

        map[0x8D] = new Opcode6502(0x8D, "STA abs", 3, cpu =>
        {
            cpu.WriteByte(cpu.GetAbsoluteAddress(), cpu.Registers.A);
            return 4;
        });

        map[0x9D] = new Opcode6502(0x9D, "STA abs,X", 3, cpu =>
        {
            cpu.WriteByte(cpu.GetAbsoluteXAddress(), cpu.Registers.A);
            return 5;
        });

        map[0x99] = new Opcode6502(0x99, "STA abs,Y", 3, cpu =>
        {
            cpu.WriteByte(cpu.GetAbsoluteYAddress(), cpu.Registers.A);
            return 5;
        });

        map[0x81] = new Opcode6502(0x81, "STA (ind,X)", 2, cpu =>
        {
            cpu.WriteByte(cpu.GetIndexedIndirectXAddress(), cpu.Registers.A);
            return 6;
        });

        map[0x91] = new Opcode6502(0x91, "STA (ind),Y", 2, cpu =>
        {
            cpu.WriteByte(cpu.GetIndirectIndexedYAddress(), cpu.Registers.A);
            return 6;
        });

        map[0x69] = new Opcode6502(0x69, "ADC #", 2, cpu =>
        {
            return DoAdc(cpu, cpu.ReadByte(cpu.GetImmediateAddress()), 2);
        });

        map[0xE9] = new Opcode6502(0xE9, "SBC #", 2, cpu =>
        {
            return DoSbc(cpu, cpu.ReadByte(cpu.GetImmediateAddress()), 2);
        });

        map[0x29] = new Opcode6502(0x29, "AND #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            cpu.Registers.A = (byte)(cpu.Registers.A & value);
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });

        map[0x09] = new Opcode6502(0x09, "ORA #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            cpu.Registers.A = (byte)(cpu.Registers.A | value);
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });

        map[0x49] = new Opcode6502(0x49, "EOR #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            cpu.Registers.A = (byte)(cpu.Registers.A ^ value);
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });

        map[0xAA] = new Opcode6502(0xAA, "TAX", 1, cpu =>
        {
            cpu.Registers.X = cpu.Registers.A;
            cpu.SetZeroAndNegative(cpu.Registers.X);
            return 2;
        });

        map[0xA8] = new Opcode6502(0xA8, "TAY", 1, cpu =>
        {
            cpu.Registers.Y = cpu.Registers.A;
            cpu.SetZeroAndNegative(cpu.Registers.Y);
            return 2;
        });

        map[0x8A] = new Opcode6502(0x8A, "TXA", 1, cpu =>
        {
            cpu.Registers.A = cpu.Registers.X;
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });

        map[0x98] = new Opcode6502(0x98, "TYA", 1, cpu =>
        {
            cpu.Registers.A = cpu.Registers.Y;
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });

        map[0x9A] = new Opcode6502(0x9A, "TXS", 1, cpu =>
        {
            cpu.Registers.SP = (ushort)(0x0100 | cpu.Registers.X);
            return 2;
        });

        map[0xBA] = new Opcode6502(0xBA, "TSX", 1, cpu =>
        {
            cpu.Registers.X = (byte)(cpu.Registers.SP & 0xFF);
            cpu.SetZeroAndNegative(cpu.Registers.X);
            return 2;
        });

        map[0x48] = new Opcode6502(0x48, "PHA", 1, cpu =>
        {
            cpu.PushByte(cpu.Registers.A);
            return 3;
        });

        map[0x68] = new Opcode6502(0x68, "PLA", 1, cpu =>
        {
            cpu.Registers.A = cpu.PullByte();
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 4;
        });

        map[0x08] = new Opcode6502(0x08, "PHP", 1, cpu =>
        {
            cpu.PushByte((byte)(cpu.Registers.P | CPU_6502A.B | 0x20));
            return 3;
        });

        map[0x28] = new Opcode6502(0x28, "PLP", 1, cpu =>
        {
            cpu.Registers.P = (byte)((cpu.PullByte() & ~CPU_6502A.B) | 0x20);
            return 4;
        });

        map[0xE8] = new Opcode6502(0xE8, "INX", 1, cpu =>
        {
            cpu.Registers.X++;
            cpu.SetZeroAndNegative(cpu.Registers.X);
            return 2;
        });

        map[0xC8] = new Opcode6502(0xC8, "INY", 1, cpu =>
        {
            cpu.Registers.Y++;
            cpu.SetZeroAndNegative(cpu.Registers.Y);
            return 2;
        });

        map[0xCA] = new Opcode6502(0xCA, "DEX", 1, cpu =>
        {
            cpu.Registers.X--;
            cpu.SetZeroAndNegative(cpu.Registers.X);
            return 2;
        });

        map[0x88] = new Opcode6502(0x88, "DEY", 1, cpu =>
        {
            cpu.Registers.Y--;
            cpu.SetZeroAndNegative(cpu.Registers.Y);
            return 2;
        });

        map[0xC9] = new Opcode6502(0xC9, "CMP #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            int result = cpu.Registers.A - value;
            cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= value);
            cpu.SetZeroAndNegative((byte)result);
            return 2;
        });

        map[0xE0] = new Opcode6502(0xE0, "CPX #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            int result = cpu.Registers.X - value;
            cpu.SetFlag(CPU_6502A.C, cpu.Registers.X >= value);
            cpu.SetZeroAndNegative((byte)result);
            return 2;
        });

        map[0xC0] = new Opcode6502(0xC0, "CPY #", 2, cpu =>
        {
            byte value = cpu.ReadByte(cpu.GetImmediateAddress());
            int result = cpu.Registers.Y - value;
            cpu.SetFlag(CPU_6502A.C, cpu.Registers.Y >= value);
            cpu.SetZeroAndNegative((byte)result);
            return 2;
        });

        map[0x10] = new Opcode6502(0x10, "BPL", 2, cpu =>
        {
            cpu.BranchRelative(!cpu.GetFlag(CPU_6502A.N));
            return 2;
        });

        map[0x30] = new Opcode6502(0x30, "BMI", 2, cpu =>
        {
            cpu.BranchRelative(cpu.GetFlag(CPU_6502A.N));
            return 2;
        });

        map[0x50] = new Opcode6502(0x50, "BVC", 2, cpu =>
        {
            cpu.BranchRelative(!cpu.GetFlag(CPU_6502A.V));
            return 2;
        });

        map[0x70] = new Opcode6502(0x70, "BVS", 2, cpu =>
        {
            cpu.BranchRelative(cpu.GetFlag(CPU_6502A.V));
            return 2;
        });

        map[0x90] = new Opcode6502(0x90, "BCC", 2, cpu =>
        {
            cpu.BranchRelative(!cpu.GetFlag(CPU_6502A.C));
            return 2;
        });

        map[0xB0] = new Opcode6502(0xB0, "BCS", 2, cpu =>
        {
            cpu.BranchRelative(cpu.GetFlag(CPU_6502A.C));
            return 2;
        });

        map[0xD0] = new Opcode6502(0xD0, "BNE", 2, cpu =>
        {
            cpu.BranchRelative(!cpu.GetFlag(CPU_6502A.Z));
            return 2;
        });

        map[0xF0] = new Opcode6502(0xF0, "BEQ", 2, cpu =>
        {
            cpu.BranchRelative(cpu.GetFlag(CPU_6502A.Z));
            return 2;
        });

        // ── ASL ──────────────────────────────────────────────────────────────────
        map[0x0A] = new Opcode6502(0x0A, "ASL A", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.C, (cpu.Registers.A & 0x80) != 0);
            cpu.Registers.A = (byte)(cpu.Registers.A << 1);
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });
        map[0x06] = new Opcode6502(0x06, "ASL zp", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)(v << 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 5;
        });
        map[0x16] = new Opcode6502(0x16, "ASL zp,X", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageXAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)(v << 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x0E] = new Opcode6502(0x0E, "ASL abs", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)(v << 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x1E] = new Opcode6502(0x1E, "ASL abs,X", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteXAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)(v << 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 7;
        });

        // ── LSR ──────────────────────────────────────────────────────────────────
        map[0x4A] = new Opcode6502(0x4A, "LSR A", 1, cpu =>
        {
            cpu.SetFlag(CPU_6502A.C, (cpu.Registers.A & 0x01) != 0);
            cpu.Registers.A = (byte)(cpu.Registers.A >> 1);
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });
        map[0x46] = new Opcode6502(0x46, "LSR zp", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)(v >> 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 5;
        });
        map[0x56] = new Opcode6502(0x56, "LSR zp,X", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageXAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)(v >> 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x4E] = new Opcode6502(0x4E, "LSR abs", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)(v >> 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x5E] = new Opcode6502(0x5E, "LSR abs,X", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteXAddress();
            byte v = cpu.ReadByte(addr);
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)(v >> 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 7;
        });

        // ── ROL ──────────────────────────────────────────────────────────────────
        map[0x2A] = new Opcode6502(0x2A, "ROL A", 1, cpu =>
        {
            int c = cpu.GetFlag(CPU_6502A.C) ? 1 : 0;
            cpu.SetFlag(CPU_6502A.C, (cpu.Registers.A & 0x80) != 0);
            cpu.Registers.A = (byte)((cpu.Registers.A << 1) | c);
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });
        map[0x26] = new Opcode6502(0x26, "ROL zp", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 1 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)((v << 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 5;
        });
        map[0x36] = new Opcode6502(0x36, "ROL zp,X", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageXAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 1 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)((v << 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x2E] = new Opcode6502(0x2E, "ROL abs", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 1 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)((v << 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x3E] = new Opcode6502(0x3E, "ROL abs,X", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteXAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 1 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x80) != 0);
            v = (byte)((v << 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 7;
        });

        // ── ROR ──────────────────────────────────────────────────────────────────
        map[0x6A] = new Opcode6502(0x6A, "ROR A", 1, cpu =>
        {
            int c = cpu.GetFlag(CPU_6502A.C) ? 0x80 : 0;
            cpu.SetFlag(CPU_6502A.C, (cpu.Registers.A & 0x01) != 0);
            cpu.Registers.A = (byte)((cpu.Registers.A >> 1) | c);
            cpu.SetZeroAndNegative(cpu.Registers.A);
            return 2;
        });
        map[0x66] = new Opcode6502(0x66, "ROR zp", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 0x80 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)((v >> 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 5;
        });
        map[0x76] = new Opcode6502(0x76, "ROR zp,X", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageXAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 0x80 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)((v >> 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x6E] = new Opcode6502(0x6E, "ROR abs", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 0x80 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)((v >> 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0x7E] = new Opcode6502(0x7E, "ROR abs,X", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteXAddress();
            byte v = cpu.ReadByte(addr);
            int c = cpu.GetFlag(CPU_6502A.C) ? 0x80 : 0;
            cpu.SetFlag(CPU_6502A.C, (v & 0x01) != 0);
            v = (byte)((v >> 1) | c);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 7;
        });

        // ── INC ──────────────────────────────────────────────────────────────────
        map[0xE6] = new Opcode6502(0xE6, "INC zp", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageAddress();
            byte v = (byte)(cpu.ReadByte(addr) + 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 5;
        });
        map[0xF6] = new Opcode6502(0xF6, "INC zp,X", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageXAddress();
            byte v = (byte)(cpu.ReadByte(addr) + 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0xEE] = new Opcode6502(0xEE, "INC abs", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteAddress();
            byte v = (byte)(cpu.ReadByte(addr) + 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0xFE] = new Opcode6502(0xFE, "INC abs,X", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteXAddress();
            byte v = (byte)(cpu.ReadByte(addr) + 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 7;
        });

        // ── DEC ──────────────────────────────────────────────────────────────────
        map[0xC6] = new Opcode6502(0xC6, "DEC zp", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageAddress();
            byte v = (byte)(cpu.ReadByte(addr) - 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 5;
        });
        map[0xD6] = new Opcode6502(0xD6, "DEC zp,X", 2, cpu =>
        {
            ushort addr = cpu.GetZeroPageXAddress();
            byte v = (byte)(cpu.ReadByte(addr) - 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0xCE] = new Opcode6502(0xCE, "DEC abs", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteAddress();
            byte v = (byte)(cpu.ReadByte(addr) - 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 6;
        });
        map[0xDE] = new Opcode6502(0xDE, "DEC abs,X", 3, cpu =>
        {
            ushort addr = cpu.GetAbsoluteXAddress();
            byte v = (byte)(cpu.ReadByte(addr) - 1);
            cpu.WriteByte(addr, v);
            cpu.SetZeroAndNegative(v);
            return 7;
        });

        // ── STX ──────────────────────────────────────────────────────────────────
        map[0x86] = new Opcode6502(0x86, "STX zp", 2, cpu => { cpu.WriteByte(cpu.GetZeroPageAddress(), cpu.Registers.X); return 3; });
        map[0x96] = new Opcode6502(0x96, "STX zp,Y", 2, cpu => { cpu.WriteByte(cpu.GetZeroPageYAddress(), cpu.Registers.X); return 4; });
        map[0x8E] = new Opcode6502(0x8E, "STX abs", 3, cpu => { cpu.WriteByte(cpu.GetAbsoluteAddress(), cpu.Registers.X); return 4; });

        // ── STY ──────────────────────────────────────────────────────────────────
        map[0x84] = new Opcode6502(0x84, "STY zp", 2, cpu => { cpu.WriteByte(cpu.GetZeroPageAddress(), cpu.Registers.Y); return 3; });
        map[0x94] = new Opcode6502(0x94, "STY zp,X", 2, cpu => { cpu.WriteByte(cpu.GetZeroPageXAddress(), cpu.Registers.Y); return 4; });
        map[0x8C] = new Opcode6502(0x8C, "STY abs", 3, cpu => { cpu.WriteByte(cpu.GetAbsoluteAddress(), cpu.Registers.Y); return 4; });

        // ── LDX remaining modes ───────────────────────────────────────────────────
        map[0xA6] = new Opcode6502(0xA6, "LDX zp", 2, cpu => { cpu.Registers.X = cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetZeroAndNegative(cpu.Registers.X); return 3; });
        map[0xB6] = new Opcode6502(0xB6, "LDX zp,Y", 2, cpu => { cpu.Registers.X = cpu.ReadByte(cpu.GetZeroPageYAddress()); cpu.SetZeroAndNegative(cpu.Registers.X); return 4; });
        map[0xAE] = new Opcode6502(0xAE, "LDX abs", 3, cpu => { cpu.Registers.X = cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetZeroAndNegative(cpu.Registers.X); return 4; });
        map[0xBE] = new Opcode6502(0xBE, "LDX abs,Y", 3, cpu => { cpu.Registers.X = cpu.ReadByte(cpu.GetAbsoluteYAddress()); cpu.SetZeroAndNegative(cpu.Registers.X); return 4; });

        // ── LDY remaining modes ───────────────────────────────────────────────────
        map[0xA4] = new Opcode6502(0xA4, "LDY zp", 2, cpu => { cpu.Registers.Y = cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetZeroAndNegative(cpu.Registers.Y); return 3; });
        map[0xB4] = new Opcode6502(0xB4, "LDY zp,X", 2, cpu => { cpu.Registers.Y = cpu.ReadByte(cpu.GetZeroPageXAddress()); cpu.SetZeroAndNegative(cpu.Registers.Y); return 4; });
        map[0xAC] = new Opcode6502(0xAC, "LDY abs", 3, cpu => { cpu.Registers.Y = cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetZeroAndNegative(cpu.Registers.Y); return 4; });
        map[0xBC] = new Opcode6502(0xBC, "LDY abs,X", 3, cpu => { cpu.Registers.Y = cpu.ReadByte(cpu.GetAbsoluteXAddress()); cpu.SetZeroAndNegative(cpu.Registers.Y); return 4; });

        // ── BIT ──────────────────────────────────────────────────────────────────
        map[0x24] = new Opcode6502(0x24, "BIT zp", 2, cpu =>
        {
            byte v = cpu.ReadByte(cpu.GetZeroPageAddress());
            cpu.SetFlag(CPU_6502A.Z, (cpu.Registers.A & v) == 0);
            cpu.SetFlag(CPU_6502A.V, (v & 0x40) != 0);
            cpu.SetFlag(CPU_6502A.N, (v & 0x80) != 0);
            return 3;
        });
        map[0x2C] = new Opcode6502(0x2C, "BIT abs", 3, cpu =>
        {
            byte v = cpu.ReadByte(cpu.GetAbsoluteAddress());
            cpu.SetFlag(CPU_6502A.Z, (cpu.Registers.A & v) == 0);
            cpu.SetFlag(CPU_6502A.V, (v & 0x40) != 0);
            cpu.SetFlag(CPU_6502A.N, (v & 0x80) != 0);
            return 4;
        });

        // ── CMP remaining modes ───────────────────────────────────────────────────
        map[0xC5] = new Opcode6502(0xC5, "CMP zp", 2, cpu => { byte v = cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.A - v)); return 3; });
        map[0xD5] = new Opcode6502(0xD5, "CMP zp,X", 2, cpu => { byte v = cpu.ReadByte(cpu.GetZeroPageXAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.A - v)); return 4; });
        map[0xCD] = new Opcode6502(0xCD, "CMP abs", 3, cpu => { byte v = cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.A - v)); return 4; });
        map[0xDD] = new Opcode6502(0xDD, "CMP abs,X", 3, cpu => { byte v = cpu.ReadByte(cpu.GetAbsoluteXAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.A - v)); return 4; });
        map[0xD9] = new Opcode6502(0xD9, "CMP abs,Y", 3, cpu => { byte v = cpu.ReadByte(cpu.GetAbsoluteYAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.A - v)); return 4; });
        map[0xC1] = new Opcode6502(0xC1, "CMP (ind,X)", 2, cpu => { byte v = cpu.ReadByte(cpu.GetIndexedIndirectXAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.A - v)); return 6; });
        map[0xD1] = new Opcode6502(0xD1, "CMP (ind),Y", 2, cpu => { byte v = cpu.ReadByte(cpu.GetIndirectIndexedYAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.A >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.A - v)); return 5; });

        // ── CPX remaining modes ───────────────────────────────────────────────────
        map[0xE4] = new Opcode6502(0xE4, "CPX zp", 2, cpu => { byte v = cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.X >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.X - v)); return 3; });
        map[0xEC] = new Opcode6502(0xEC, "CPX abs", 3, cpu => { byte v = cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.X >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.X - v)); return 4; });

        // ── CPY remaining modes ───────────────────────────────────────────────────
        map[0xC4] = new Opcode6502(0xC4, "CPY zp", 2, cpu => { byte v = cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.Y >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.Y - v)); return 3; });
        map[0xCC] = new Opcode6502(0xCC, "CPY abs", 3, cpu => { byte v = cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetFlag(CPU_6502A.C, cpu.Registers.Y >= v); cpu.SetZeroAndNegative((byte)(cpu.Registers.Y - v)); return 4; });

        // ── ADC remaining modes ───────────────────────────────────────────────────
        map[0x65] = new Opcode6502(0x65, "ADC zp", 2, cpu => { return DoAdc(cpu, cpu.ReadByte(cpu.GetZeroPageAddress()), 3); });
        map[0x75] = new Opcode6502(0x75, "ADC zp,X", 2, cpu => { return DoAdc(cpu, cpu.ReadByte(cpu.GetZeroPageXAddress()), 4); });
        map[0x6D] = new Opcode6502(0x6D, "ADC abs", 3, cpu => { return DoAdc(cpu, cpu.ReadByte(cpu.GetAbsoluteAddress()), 4); });
        map[0x7D] = new Opcode6502(0x7D, "ADC abs,X", 3, cpu => { return DoAdc(cpu, cpu.ReadByte(cpu.GetAbsoluteXAddress()), 4); });
        map[0x79] = new Opcode6502(0x79, "ADC abs,Y", 3, cpu => { return DoAdc(cpu, cpu.ReadByte(cpu.GetAbsoluteYAddress()), 4); });
        map[0x61] = new Opcode6502(0x61, "ADC (ind,X)", 2, cpu => { return DoAdc(cpu, cpu.ReadByte(cpu.GetIndexedIndirectXAddress()), 6); });
        map[0x71] = new Opcode6502(0x71, "ADC (ind),Y", 2, cpu => { return DoAdc(cpu, cpu.ReadByte(cpu.GetIndirectIndexedYAddress()), 5); });

        // ── SBC remaining modes ───────────────────────────────────────────────────
        map[0xE5] = new Opcode6502(0xE5, "SBC zp", 2, cpu => { return DoSbc(cpu, cpu.ReadByte(cpu.GetZeroPageAddress()), 3); });
        map[0xF5] = new Opcode6502(0xF5, "SBC zp,X", 2, cpu => { return DoSbc(cpu, cpu.ReadByte(cpu.GetZeroPageXAddress()), 4); });
        map[0xED] = new Opcode6502(0xED, "SBC abs", 3, cpu => { return DoSbc(cpu, cpu.ReadByte(cpu.GetAbsoluteAddress()), 4); });
        map[0xFD] = new Opcode6502(0xFD, "SBC abs,X", 3, cpu => { return DoSbc(cpu, cpu.ReadByte(cpu.GetAbsoluteXAddress()), 4); });
        map[0xF9] = new Opcode6502(0xF9, "SBC abs,Y", 3, cpu => { return DoSbc(cpu, cpu.ReadByte(cpu.GetAbsoluteYAddress()), 4); });
        map[0xE1] = new Opcode6502(0xE1, "SBC (ind,X)", 2, cpu => { return DoSbc(cpu, cpu.ReadByte(cpu.GetIndexedIndirectXAddress()), 6); });
        map[0xF1] = new Opcode6502(0xF1, "SBC (ind),Y", 2, cpu => { return DoSbc(cpu, cpu.ReadByte(cpu.GetIndirectIndexedYAddress()), 5); });

        // ── AND remaining modes ───────────────────────────────────────────────────
        map[0x25] = new Opcode6502(0x25, "AND zp", 2, cpu => { cpu.Registers.A &= cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 3; });
        map[0x35] = new Opcode6502(0x35, "AND zp,X", 2, cpu => { cpu.Registers.A &= cpu.ReadByte(cpu.GetZeroPageXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x2D] = new Opcode6502(0x2D, "AND abs", 3, cpu => { cpu.Registers.A &= cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x3D] = new Opcode6502(0x3D, "AND abs,X", 3, cpu => { cpu.Registers.A &= cpu.ReadByte(cpu.GetAbsoluteXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x39] = new Opcode6502(0x39, "AND abs,Y", 3, cpu => { cpu.Registers.A &= cpu.ReadByte(cpu.GetAbsoluteYAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x21] = new Opcode6502(0x21, "AND (ind,X)", 2, cpu => { cpu.Registers.A &= cpu.ReadByte(cpu.GetIndexedIndirectXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 6; });
        map[0x31] = new Opcode6502(0x31, "AND (ind),Y", 2, cpu => { cpu.Registers.A &= cpu.ReadByte(cpu.GetIndirectIndexedYAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 5; });

        // ── ORA remaining modes ───────────────────────────────────────────────────
        map[0x05] = new Opcode6502(0x05, "ORA zp", 2, cpu => { cpu.Registers.A |= cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 3; });
        map[0x15] = new Opcode6502(0x15, "ORA zp,X", 2, cpu => { cpu.Registers.A |= cpu.ReadByte(cpu.GetZeroPageXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x0D] = new Opcode6502(0x0D, "ORA abs", 3, cpu => { cpu.Registers.A |= cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x1D] = new Opcode6502(0x1D, "ORA abs,X", 3, cpu => { cpu.Registers.A |= cpu.ReadByte(cpu.GetAbsoluteXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x19] = new Opcode6502(0x19, "ORA abs,Y", 3, cpu => { cpu.Registers.A |= cpu.ReadByte(cpu.GetAbsoluteYAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x01] = new Opcode6502(0x01, "ORA (ind,X)", 2, cpu => { cpu.Registers.A |= cpu.ReadByte(cpu.GetIndexedIndirectXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 6; });
        map[0x11] = new Opcode6502(0x11, "ORA (ind),Y", 2, cpu => { cpu.Registers.A |= cpu.ReadByte(cpu.GetIndirectIndexedYAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 5; });

        // ── EOR remaining modes ───────────────────────────────────────────────────
        map[0x45] = new Opcode6502(0x45, "EOR zp", 2, cpu => { cpu.Registers.A ^= cpu.ReadByte(cpu.GetZeroPageAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 3; });
        map[0x55] = new Opcode6502(0x55, "EOR zp,X", 2, cpu => { cpu.Registers.A ^= cpu.ReadByte(cpu.GetZeroPageXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x4D] = new Opcode6502(0x4D, "EOR abs", 3, cpu => { cpu.Registers.A ^= cpu.ReadByte(cpu.GetAbsoluteAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x5D] = new Opcode6502(0x5D, "EOR abs,X", 3, cpu => { cpu.Registers.A ^= cpu.ReadByte(cpu.GetAbsoluteXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x59] = new Opcode6502(0x59, "EOR abs,Y", 3, cpu => { cpu.Registers.A ^= cpu.ReadByte(cpu.GetAbsoluteYAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 4; });
        map[0x41] = new Opcode6502(0x41, "EOR (ind,X)", 2, cpu => { cpu.Registers.A ^= cpu.ReadByte(cpu.GetIndexedIndirectXAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 6; });
        map[0x51] = new Opcode6502(0x51, "EOR (ind),Y", 2, cpu => { cpu.Registers.A ^= cpu.ReadByte(cpu.GetIndirectIndexedYAddress()); cpu.SetZeroAndNegative(cpu.Registers.A); return 5; });

        // undocumented NOP-like opcodes
        byte[] undocumentedNops = [0x1A, 0x3A, 0x5A, 0x7A, 0xDA, 0xFA, 0x80, 0x82, 0x89, 0xC2, 0xE2, 0x04, 0x44, 0x64, 0x14, 0x34, 0x54, 0x74, 0xD4, 0xF4, 0x0C, 0x1C, 0x3C, 0x5C, 0x7C, 0xDC, 0xFC];
        foreach (byte opcode in undocumentedNops)
        {
            ushort size = opcode switch
            {
                0x0C => 3,
                0x1C or 0x3C or 0x5C or 0x7C or 0xDC or 0xFC => 3,
                0x04 or 0x44 or 0x64 or 0x14 or 0x34 or 0x54 or 0x74 or 0xD4 or 0xF4 or 0x80 or 0x82 or 0x89 or 0xC2 or 0xE2 => 2,
                _ => 1,
            };

            map[opcode] = new Opcode6502(opcode, "NOP*", size, _ => 2);
        }

        // undocumented LAX variants
        byte[] laxOpcodes = [0xA7, 0xB7, 0xAF, 0xBF, 0xA3, 0xB3];
        foreach (byte opcode in laxOpcodes)
        {
            map[opcode] = new Opcode6502(opcode, "LAX*", opcode is 0xAF or 0xBF ? (ushort)3 : (ushort)2, cpu =>
            {
                ushort addr = opcode switch
                {
                    0xA7 => cpu.GetZeroPageAddress(),
                    0xB7 => cpu.GetZeroPageYAddress(),
                    0xAF => cpu.GetAbsoluteAddress(),
                    0xBF => cpu.GetAbsoluteYAddress(),
                    0xA3 => cpu.GetIndexedIndirectXAddress(),
                    0xB3 => cpu.GetIndirectIndexedYAddress(),
                    _ => cpu.GetImmediateAddress(),
                };
                byte value = cpu.ReadByte(addr);
                cpu.Registers.A = value;
                cpu.Registers.X = value;
                cpu.SetZeroAndNegative(value);
                return 4;
            });
        }

        // undocumented SAX variants
        byte[] saxOpcodes = [0x87, 0x97, 0x8F, 0x83];
        foreach (byte opcode in saxOpcodes)
        {
            map[opcode] = new Opcode6502(opcode, "SAX*", opcode == 0x8F ? (ushort)3 : (ushort)2, cpu =>
            {
                byte value = (byte)(cpu.Registers.A & cpu.Registers.X);
                ushort addr = opcode switch
                {
                    0x87 => cpu.GetZeroPageAddress(),
                    0x97 => cpu.GetZeroPageYAddress(),
                    0x8F => cpu.GetAbsoluteAddress(),
                    0x83 => cpu.GetIndexedIndirectXAddress(),
                    _ => cpu.GetZeroPageAddress(),
                };
                cpu.WriteByte(addr, value);
                return 4;
            });
        }

        return map;
    }

    private static int DoAdc(CPU_6502A cpu, byte value, int cycles)
    {
        int carry = cpu.GetFlag(CPU_6502A.C) ? 1 : 0;
        int result = cpu.Registers.A + value + carry;
        byte r = (byte)result;
        cpu.SetFlag(CPU_6502A.C, result > 0xFF);
        cpu.SetFlag(CPU_6502A.V, (~(cpu.Registers.A ^ value) & (cpu.Registers.A ^ r) & 0x80) != 0);
        cpu.Registers.A = r;
        cpu.SetZeroAndNegative(r);
        return cycles;
    }

    private static int DoSbc(CPU_6502A cpu, byte value, int cycles)
    {
        int carry = cpu.GetFlag(CPU_6502A.C) ? 0 : 1;
        int result = cpu.Registers.A - value - carry;
        byte r = (byte)result;
        cpu.SetFlag(CPU_6502A.C, result >= 0);
        cpu.SetFlag(CPU_6502A.V, ((cpu.Registers.A ^ value) & (cpu.Registers.A ^ r) & 0x80) != 0);
        cpu.Registers.A = r;
        cpu.SetZeroAndNegative(r);
        return cycles;
    }
}
