namespace Emulator.System._8088;

public partial class CPU
{
    private byte? _repPrefix; // 0xF2 (REPNZ) or 0xF3 (REP/REPZ)

    private void PopulateExtendedOpcodes()
    {
        // -------------------------------------------------------------
        // CATEGORY A & D: Standard 2-Operand Arithmetic & Logic
        // -------------------------------------------------------------

        // 0x00 - 0x05: ADD
        _opcodeTable[0x00] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(Alu.Add8(Registers, rm.Value, src));
        };
        _opcodeTable[0x01] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(Alu.Add16(Registers, rm.Value, src));
        };
        _opcodeTable[0x02] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, Alu.Add8(Registers, dst, rm.Value));
        };
        _opcodeTable[0x03] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, Alu.Add16(Registers, dst, rm.Value));
        };
        _opcodeTable[0x04] = () => Registers.AL = Alu.Add8(Registers, Registers.AL, Decoder.FetchByte());
        _opcodeTable[0x05] = () => Registers.AX = Alu.Add16(Registers, Registers.AX, Decoder.FetchWord());

        // 0x08 - 0x0D: OR
        _opcodeTable[0x08] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(Alu.Or8(Registers, rm.Value, src));
        };
        _opcodeTable[0x09] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(Alu.Or16(Registers, rm.Value, src));
        };
        _opcodeTable[0x0A] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, Alu.Or8(Registers, dst, rm.Value));
        };
        _opcodeTable[0x0B] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, Alu.Or16(Registers, dst, rm.Value));
        };
        _opcodeTable[0x0C] = () => Registers.AL = Alu.Or8(Registers, Registers.AL, Decoder.FetchByte());
        _opcodeTable[0x0D] = () => Registers.AX = Alu.Or16(Registers, Registers.AX, Decoder.FetchWord());

        // 0x10 - 0x15: ADC
        _opcodeTable[0x10] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(Alu.Add8(Registers, rm.Value, src, carryIn: true));
        };
        _opcodeTable[0x11] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(Alu.Add16(Registers, rm.Value, src, carryIn: true));
        };
        _opcodeTable[0x12] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, Alu.Add8(Registers, dst, rm.Value, carryIn: true));
        };
        _opcodeTable[0x13] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, Alu.Add16(Registers, dst, rm.Value, carryIn: true));
        };
        _opcodeTable[0x14] = () => Registers.AL = Alu.Add8(Registers, Registers.AL, Decoder.FetchByte(), carryIn: true);
        _opcodeTable[0x15] = () => Registers.AX = Alu.Add16(Registers, Registers.AX, Decoder.FetchWord(), carryIn: true);

        // 0x18 - 0x1D: SBB
        _opcodeTable[0x18] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(Alu.Sub8(Registers, rm.Value, src, borrowIn: true));
        };
        _opcodeTable[0x19] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(Alu.Sub16(Registers, rm.Value, src, borrowIn: true));
        };
        _opcodeTable[0x1A] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, Alu.Sub8(Registers, dst, rm.Value, borrowIn: true));
        };
        _opcodeTable[0x1B] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, Alu.Sub16(Registers, dst, rm.Value, borrowIn: true));
        };
        _opcodeTable[0x1C] = () => Registers.AL = Alu.Sub8(Registers, Registers.AL, Decoder.FetchByte(), borrowIn: true);
        _opcodeTable[0x1D] = () => Registers.AX = Alu.Sub16(Registers, Registers.AX, Decoder.FetchWord(), borrowIn: true);

        // 0x20 - 0x25: AND
        _opcodeTable[0x20] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(Alu.And8(Registers, rm.Value, src));
        };
        _opcodeTable[0x21] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(Alu.And16(Registers, rm.Value, src));
        };
        _opcodeTable[0x22] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, Alu.And8(Registers, dst, rm.Value));
        };
        _opcodeTable[0x23] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, Alu.And16(Registers, dst, rm.Value));
        };
        _opcodeTable[0x24] = () => Registers.AL = Alu.And8(Registers, Registers.AL, Decoder.FetchByte());
        _opcodeTable[0x25] = () => Registers.AX = Alu.And16(Registers, Registers.AX, Decoder.FetchWord());

        // 0x28 - 0x2D: SUB
        _opcodeTable[0x28] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(Alu.Sub8(Registers, rm.Value, src));
        };
        _opcodeTable[0x29] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(Alu.Sub16(Registers, rm.Value, src));
        };
        _opcodeTable[0x2A] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, Alu.Sub8(Registers, dst, rm.Value));
        };
        _opcodeTable[0x2B] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, Alu.Sub16(Registers, dst, rm.Value));
        };
        _opcodeTable[0x2C] = () => Registers.AL = Alu.Sub8(Registers, Registers.AL, Decoder.FetchByte());
        _opcodeTable[0x2D] = () => Registers.AX = Alu.Sub16(Registers, Registers.AX, Decoder.FetchWord());

        // 0x30 - 0x35: XOR
        _opcodeTable[0x30] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(Alu.Xor8(Registers, rm.Value, src));
        };
        _opcodeTable[0x31] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(Alu.Xor16(Registers, rm.Value, src));
        };
        _opcodeTable[0x32] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, Alu.Xor8(Registers, dst, rm.Value));
        };
        _opcodeTable[0x33] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, Alu.Xor16(Registers, dst, rm.Value));
        };
        _opcodeTable[0x34] = () => Registers.AL = Alu.Xor8(Registers, Registers.AL, Decoder.FetchByte());
        _opcodeTable[0x35] = () => Registers.AX = Alu.Xor16(Registers, Registers.AX, Decoder.FetchWord());

        // 0x38 - 0x3D: CMP
        _opcodeTable[0x38] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            Alu.Sub8(Registers, rm.Value, src);
        };
        _opcodeTable[0x39] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            Alu.Sub16(Registers, rm.Value, src);
        };
        _opcodeTable[0x3A] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Alu.Sub8(Registers, dst, rm.Value);
        };
        _opcodeTable[0x3B] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Alu.Sub16(Registers, dst, rm.Value);
        };
        _opcodeTable[0x3C] = () => Alu.Sub8(Registers, Registers.AL, Decoder.FetchByte());
        _opcodeTable[0x3D] = () => Alu.Sub16(Registers, Registers.AX, Decoder.FetchWord());

        // TEST r/m, r
        _opcodeTable[0x84] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            Alu.And8(Registers, rm.Value, Registers.GetRegister8(modrm.Reg));
        };
        _opcodeTable[0x85] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            Alu.And16(Registers, rm.Value, Registers.GetRegister16(modrm.Reg));
        };

        // 0x86: XCHG r/m8, r8
        _opcodeTable[0x86] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte regVal = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, rm.Value);
            rm.WriteBack(regVal);
        };

        // 0x87: XCHG r/m16, r16
        _opcodeTable[0x87] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort regVal = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, rm.Value);
            rm.WriteBack(regVal);
        };

        // -------------------------------------------------------------
        // GROUP OPCODES (0x80-0x83, 0xD0-0xD3, 0xF6-0xF7, 0xFE-0xFF)
        // -------------------------------------------------------------
        _opcodeTable[0x80] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte imm = Decoder.FetchByte();
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.Add8(Registers, rm.Value, imm),
                1 => Alu.Or8(Registers, rm.Value, imm),
                2 => Alu.Add8(Registers, rm.Value, imm, carryIn: true),
                3 => Alu.Sub8(Registers, rm.Value, imm, borrowIn: true),
                4 => Alu.And8(Registers, rm.Value, imm),
                5 => Alu.Sub8(Registers, rm.Value, imm),
                6 => Alu.Xor8(Registers, rm.Value, imm),
                7 => rm.Value,
                _ => rm.Value
            });
            if (modrm.Reg == 7) Alu.Sub8(Registers, rm.Value, imm);
        };
        _opcodeTable[0x81] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort imm = Decoder.FetchWord();
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.Add16(Registers, rm.Value, imm),
                1 => Alu.Or16(Registers, rm.Value, imm),
                2 => Alu.Add16(Registers, rm.Value, imm, carryIn: true),
                3 => Alu.Sub16(Registers, rm.Value, imm, borrowIn: true),
                4 => Alu.And16(Registers, rm.Value, imm),
                5 => Alu.Sub16(Registers, rm.Value, imm),
                6 => Alu.Xor16(Registers, rm.Value, imm),
                7 => rm.Value,
                _ => rm.Value
            });
            if (modrm.Reg == 7) Alu.Sub16(Registers, rm.Value, imm);
        };
        _opcodeTable[0x82] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte imm = Decoder.FetchByte();
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.Add8(Registers, rm.Value, imm),
                1 => Alu.Or8(Registers, rm.Value, imm),
                2 => Alu.Add8(Registers, rm.Value, imm, carryIn: true),
                3 => Alu.Sub8(Registers, rm.Value, imm, borrowIn: true),
                4 => Alu.And8(Registers, rm.Value, imm),
                5 => Alu.Sub8(Registers, rm.Value, imm),
                6 => Alu.Xor8(Registers, rm.Value, imm),
                7 => rm.Value,
                _ => rm.Value
            });
            if (modrm.Reg == 7) Alu.Sub8(Registers, rm.Value, imm);
        };
        _opcodeTable[0x83] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort imm = (ushort)(sbyte)Decoder.FetchByte();
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.Add16(Registers, rm.Value, imm),
                1 => Alu.Or16(Registers, rm.Value, imm),
                2 => Alu.Add16(Registers, rm.Value, imm, carryIn: true),
                3 => Alu.Sub16(Registers, rm.Value, imm, borrowIn: true),
                4 => Alu.And16(Registers, rm.Value, imm),
                5 => Alu.Sub16(Registers, rm.Value, imm),
                6 => Alu.Xor16(Registers, rm.Value, imm),
                7 => rm.Value,
                _ => rm.Value
            });
            if (modrm.Reg == 7) Alu.Sub16(Registers, rm.Value, imm);
        };

        _opcodeTable[0xD0] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.RotateLeft8(Registers, rm.Value, 1),
                1 => Alu.RotateRight8(Registers, rm.Value, 1),
                2 => Alu.RotateLeftCarry8(Registers, rm.Value, 1),
                3 => Alu.RotateRightCarry8(Registers, rm.Value, 1),
                4 => Alu.ShiftLeft8(Registers, rm.Value, 1),
                5 => Alu.ShiftRight8(Registers, rm.Value, 1),
                7 => Alu.ShiftArithmeticRight8(Registers, rm.Value, 1),
                _ => rm.Value
            });
        };
        _opcodeTable[0xD1] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.RotateLeft16(Registers, rm.Value, 1),
                1 => Alu.RotateRight16(Registers, rm.Value, 1),
                2 => Alu.RotateLeftCarry16(Registers, rm.Value, 1),
                3 => Alu.RotateRightCarry16(Registers, rm.Value, 1),
                4 => Alu.ShiftLeft16(Registers, rm.Value, 1),
                5 => Alu.ShiftRight16(Registers, rm.Value, 1),
                7 => Alu.ShiftArithmeticRight16(Registers, rm.Value, 1),
                _ => rm.Value
            });
        };
        _opcodeTable[0xD2] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            int count = Registers.CL;
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.RotateLeft8(Registers, rm.Value, count),
                1 => Alu.RotateRight8(Registers, rm.Value, count),
                2 => Alu.RotateLeftCarry8(Registers, rm.Value, count),
                3 => Alu.RotateRightCarry8(Registers, rm.Value, count),
                4 => Alu.ShiftLeft8(Registers, rm.Value, count),
                5 => Alu.ShiftRight8(Registers, rm.Value, count),
                7 => Alu.ShiftArithmeticRight8(Registers, rm.Value, count),
                _ => rm.Value
            });
        };
        _opcodeTable[0xD3] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            int count = Registers.CL;
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.RotateLeft16(Registers, rm.Value, count),
                1 => Alu.RotateRight16(Registers, rm.Value, count),
                2 => Alu.RotateLeftCarry16(Registers, rm.Value, count),
                3 => Alu.RotateRightCarry16(Registers, rm.Value, count),
                4 => Alu.ShiftLeft16(Registers, rm.Value, count),
                5 => Alu.ShiftRight16(Registers, rm.Value, count),
                7 => Alu.ShiftArithmeticRight16(Registers, rm.Value, count),
                _ => rm.Value
            });
        };

        _opcodeTable[0xF6] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            switch (modrm.Reg)
            {
                case 0: Alu.And8(Registers, rm.Value, Decoder.FetchByte()); break;
                case 2: rm.WriteBack((byte)~rm.Value); break;
                case 3: rm.WriteBack(Alu.Sub8(Registers, 0, rm.Value)); break;
                case 4:
                    {
                        ushort result = (ushort)(Registers.AL * rm.Value);
                        Registers.AX = result;
                        bool upper = Registers.AH != 0;
                        Registers.SetFlag(CpuFlags.Carry, upper);
                        Registers.SetFlag(CpuFlags.Overflow, upper);
                        break;
                    }
                case 5:
                    {
                        short result = (short)((sbyte)Registers.AL * (sbyte)rm.Value);
                        Registers.AX = (ushort)result;
                        bool overflow = Registers.AH != ((Registers.AL & 0x80) != 0 ? 0xFF : 0x00);
                        Registers.SetFlag(CpuFlags.Carry, overflow);
                        Registers.SetFlag(CpuFlags.Overflow, overflow);
                        break;
                    }
                case 6:
                    {
                        if (rm.Value == 0) { TriggerInterrupt(0); break; }
                        uint dividend = Registers.AX;
                        uint quotient = dividend / rm.Value;
                        if (quotient > 0xFF) { TriggerInterrupt(0); break; }
                        Registers.AL = (byte)quotient;
                        Registers.AH = (byte)(dividend % rm.Value);
                        break;
                    }
                case 7:
                    {
                        if (rm.Value == 0) { TriggerInterrupt(0); break; }
                        int dividend = (short)Registers.AX;
                        int divisor = (sbyte)rm.Value;
                        int quotient = dividend / divisor;
                        if (quotient > 127 || quotient < -128) { TriggerInterrupt(0); break; }
                        Registers.AL = (byte)(sbyte)quotient;
                        Registers.AH = (byte)(sbyte)(dividend % divisor);
                        break;
                    }
            }
        };
        _opcodeTable[0xF7] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            switch (modrm.Reg)
            {
                case 0: Alu.And16(Registers, rm.Value, Decoder.FetchWord()); break;
                case 2: rm.WriteBack((ushort)~rm.Value); break;
                case 3: rm.WriteBack(Alu.Sub16(Registers, 0, rm.Value)); break;
                case 4:
                    {
                        uint result = (uint)Registers.AX * rm.Value;
                        Registers.AX = (ushort)(result & 0xFFFF);
                        Registers.DX = (ushort)(result >> 16);
                        bool upper = Registers.DX != 0;
                        Registers.SetFlag(CpuFlags.Carry, upper);
                        Registers.SetFlag(CpuFlags.Overflow, upper);
                        break;
                    }
                case 5:
                    {
                        int result = (short)Registers.AX * (short)rm.Value;
                        Registers.AX = (ushort)(result & 0xFFFF);
                        Registers.DX = (ushort)((uint)result >> 16);
                        bool overflow = Registers.DX != ((Registers.AX & 0x8000) != 0 ? 0xFFFF : 0x0000);
                        Registers.SetFlag(CpuFlags.Carry, overflow);
                        Registers.SetFlag(CpuFlags.Overflow, overflow);
                        break;
                    }
                case 6:
                    {
                        if (rm.Value == 0) { TriggerInterrupt(0); break; }
                        uint dividend = ((uint)Registers.DX << 16) | Registers.AX;
                        uint quotient = dividend / rm.Value;
                        if (quotient > 0xFFFF) { TriggerInterrupt(0); break; }
                        Registers.AX = (ushort)quotient;
                        Registers.DX = (ushort)(dividend % rm.Value);
                        break;
                    }
                case 7:
                    {
                        if (rm.Value == 0) { TriggerInterrupt(0); break; }
                        long dividend = (int)(((uint)Registers.DX << 16) | Registers.AX);
                        long divisor = (short)rm.Value;
                        long quotient = dividend / divisor;
                        if (quotient > 32767 || quotient < -32768) { TriggerInterrupt(0); break; }
                        Registers.AX = (ushort)(short)quotient;
                        Registers.DX = (ushort)(short)(dividend % divisor);
                        break;
                    }
            }
        };

        _opcodeTable[0xFE] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            bool oldCF = Registers.HasFlag(CpuFlags.Carry);
            if (modrm.Reg == 0) rm.WriteBack(Alu.Add8(Registers, rm.Value, 1));
            if (modrm.Reg == 1) rm.WriteBack(Alu.Dec8(Registers, rm.Value));
            Registers.SetFlag(CpuFlags.Carry, oldCF);
        };
        _opcodeTable[0xFF] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            switch (modrm.Reg)
            {
                case 0:
                    {
                        bool oldCF1 = Registers.HasFlag(CpuFlags.Carry);
                        rm.WriteBack(Alu.Add16(Registers, rm.Value, 1));
                        Registers.SetFlag(CpuFlags.Carry, oldCF1);
                        break;
                    }
                case 1:
                    rm.WriteBack(Alu.Dec16(Registers, rm.Value));
                    break;
                case 2:
                    Push(Registers.IP);
                    Registers.IP = rm.Value;
                    break;
                case 3:
                    {
                        ushort ea = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg3);
                        uint ptr = InstructionDecoder.CalculatePhysicalAddress(seg3, ea);
                        ushort farIP = Bus.ReadWord(ptr);
                        ushort farCS = Bus.ReadWord(ptr + 2);
                        Push(Registers.CS);
                        Push(Registers.IP);
                        Registers.CS = farCS;
                        Registers.IP = farIP;
                        break;
                    }
                case 4:
                    Registers.IP = rm.Value;
                    break;
                case 5:
                    {
                        ushort ea = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg5);
                        uint ptr = InstructionDecoder.CalculatePhysicalAddress(seg5, ea);
                        ushort farIP = Bus.ReadWord(ptr);
                        ushort farCS = Bus.ReadWord(ptr + 2);
                        Registers.CS = farCS;
                        Registers.IP = farIP;
                        break;
                    }
                case 6:
                    Push(rm.Value);
                    break;
            }
        };

        // -------------------------------------------------------------
        // CATEGORY A: INC / DEC Short Opcodes (0x40 - 0x4F)
        // -------------------------------------------------------------
        for (int i = 0; i < 8; i++)
        {
            int reg = i;
            _opcodeTable[0x40 + i] = () => // INC reg16
            {
                bool oldCF = Registers.HasFlag(CpuFlags.Carry);
                Registers.SetRegister16(reg, Alu.Add16(Registers, Registers.GetRegister16(reg), 1));
                Registers.SetFlag(CpuFlags.Carry, oldCF); // INC does not affect CF
            };
            _opcodeTable[0x48 + i] = () => // DEC reg16
            {
                Registers.SetRegister16(reg, Alu.Dec16(Registers, Registers.GetRegister16(reg)));
            };
        }

        // -------------------------------------------------------------
        // CATEGORY A: PUSH / POP Registers & Segment Registers
        // -------------------------------------------------------------
        for (int i = 0; i < 8; i++)
        {
            int reg = i;
            _opcodeTable[0x50 + i] = () => Push(Registers.GetRegister16(reg)); // PUSH reg16
            _opcodeTable[0x58 + i] = () => Registers.SetRegister16(reg, Pop()); // POP reg16
        }

        _opcodeTable[0x06] = () => Push(Registers.ES);
        _opcodeTable[0x07] = () => Registers.ES = Pop();
        _opcodeTable[0x0E] = () => Push(Registers.CS);
        _opcodeTable[0x16] = () => Push(Registers.SS);
        _opcodeTable[0x17] = () => Registers.SS = Pop();
        _opcodeTable[0x1E] = () => Push(Registers.DS);
        _opcodeTable[0x1F] = () => Registers.DS = Pop();

        _opcodeTable[0x9C] = () => Push(Registers.FlagsToUshort()); // PUSHF
        _opcodeTable[0x9D] = () => Registers.UshortToFlags(Pop()); // POPF

        // 0x98: CBW — sign-extend AL into AX
        _opcodeTable[0x98] = () =>
        {
            Registers.AH = (Registers.AL & 0x80) != 0 ? (byte)0xFF : (byte)0x00;
        };

        // 0x99: CWD — sign-extend AX into DX:AX
        _opcodeTable[0x99] = () =>
        {
            Registers.DX = (Registers.AX & 0x8000) != 0 ? (ushort)0xFFFF : (ushort)0x0000;
        };

        // -------------------------------------------------------------
        // CATEGORY B: Conditional Jumps (Jcc - 0x70 to 0x7F)
        // -------------------------------------------------------------
        _opcodeTable[0x70] = () => // JO
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (Registers.HasFlag(CpuFlags.Overflow))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x71] = () => // JNO
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (!Registers.HasFlag(CpuFlags.Overflow))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x72] = () => // JC / JB / JNAE
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (Registers.HasFlag(CpuFlags.Carry))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x73] = () => // JNC / JAE / JNB
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (!Registers.HasFlag(CpuFlags.Carry))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x74] = () => // JZ / JE
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (Registers.HasFlag(CpuFlags.Zero))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x75] = () => // JNZ / JNE
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (!Registers.HasFlag(CpuFlags.Zero))
                Registers.IP = (ushort)(Registers.IP + offset);
        };

        _opcodeTable[0x76] = () => // JBE / JNA  (CF=1 OR ZF=1)
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (Registers.HasFlag(CpuFlags.Carry) || Registers.HasFlag(CpuFlags.Zero))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x77] = () => // JNBE / JA  (CF=0 AND ZF=0)
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (!Registers.HasFlag(CpuFlags.Carry) && !Registers.HasFlag(CpuFlags.Zero))
                Registers.IP = (ushort)(Registers.IP + offset);
        };

        _opcodeTable[0x78] = () => // JS
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (Registers.HasFlag(CpuFlags.Sign))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x79] = () => // JNS
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (!Registers.HasFlag(CpuFlags.Sign))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x7A] = () => // JP / JPE
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (Registers.HasFlag(CpuFlags.Parity))
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x7B] = () => // JNP / SPO
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (!Registers.HasFlag(CpuFlags.Parity))
                Registers.IP = (ushort)(Registers.IP + offset);
        };

        _opcodeTable[0x7C] = () => // JL / JNGE  (SF != OF)
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            bool sf = Registers.HasFlag(CpuFlags.Sign);
            bool of = Registers.HasFlag(CpuFlags.Overflow);
            if (sf != of)
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x7D] = () => // JGE / JNL  (SF == OF)
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            bool sf = Registers.HasFlag(CpuFlags.Sign);
            bool of = Registers.HasFlag(CpuFlags.Overflow);
            if (sf == of)
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x7E] = () => // JLE / JNG  (ZF=1 OR SF!=OF)
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            bool sf = Registers.HasFlag(CpuFlags.Sign);
            bool of = Registers.HasFlag(CpuFlags.Overflow);
            if (Registers.HasFlag(CpuFlags.Zero) || sf != of)
                Registers.IP = (ushort)(Registers.IP + offset);
        };
        _opcodeTable[0x7F] = () => // JG / JNLE  (ZF=0 AND SF==OF)
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            bool sf = Registers.HasFlag(CpuFlags.Sign);
            bool of = Registers.HasFlag(CpuFlags.Overflow);
            if (!Registers.HasFlag(CpuFlags.Zero) && sf == of)
                Registers.IP = (ushort)(Registers.IP + offset);
        };

        // 0xE0: LOOPNZ, 0xE1: LOOPZ, 0xE2: LOOP, 0xE3: JCXZ
        _opcodeTable[0xE0] = () => // LOOPNZ / LOOPNE rel8
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            Registers.CX--;
            bool taken = Registers.CX != 0 && !Registers.HasFlag(CpuFlags.Zero);
            if (taken)
                Registers.IP = (ushort)(Registers.IP + offset);
            SetInstructionCycles(taken ? 19UL : 5UL);
        };
        _opcodeTable[0xE1] = () => // LOOPZ / LOOPE rel8
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            Registers.CX--;
            bool taken = Registers.CX != 0 && Registers.HasFlag(CpuFlags.Zero);
            if (taken)
                Registers.IP = (ushort)(Registers.IP + offset);
            SetInstructionCycles(taken ? 19UL : 5UL);
        };
        _opcodeTable[0xE2] = () => // LOOP rel8
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            Registers.CX--;
            bool taken = Registers.CX != 0;
            if (taken)
                Registers.IP = (ushort)(Registers.IP + offset);
            SetInstructionCycles(taken ? 17UL : 5UL);
        };
        _opcodeTable[0xE3] = () => // JCXZ rel8
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            bool taken = Registers.CX == 0;
            if (taken)
                Registers.IP = (ushort)(Registers.IP + offset);
            SetInstructionCycles(taken ? 18UL : 6UL);
        };

        // -------------------------------------------------------------
        // CATEGORY B: Calls & Returns
        // -------------------------------------------------------------
        _opcodeTable[0xE8] = () => // CALL near rel16
        {
            short offset = (short)Decoder.FetchWord();
            Push(Registers.IP);
            Registers.IP = (ushort)(Registers.IP + offset);
        };

        _opcodeTable[0xE9] = () => // JMP near rel16
        {
            short offset = (short)Decoder.FetchWord();
            Registers.IP = (ushort)(Registers.IP + offset);
        };

        _opcodeTable[0xEA] = () => // JMP FAR ptr16:16
        {
            ushort newIP = Decoder.FetchWord();
            ushort newCS = Decoder.FetchWord();
            Registers.IP = newIP;
            Registers.CS = newCS;
        };

        _opcodeTable[0xEB] = () => // JMP short rel8
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            Registers.IP = (ushort)(Registers.IP + offset);
        };

        _opcodeTable[0x9A] = () => // CALL FAR ptr16:16
        {
            ushort newIP = Decoder.FetchWord();
            ushort newCS = Decoder.FetchWord();
            Push(Registers.CS);
            Push(Registers.IP);
            Registers.CS = newCS;
            Registers.IP = newIP;
        };

        _opcodeTable[0xC3] = () => Registers.IP = Pop(); // RET near
        _opcodeTable[0xC2] = () => // RET near imm16
        {
            ushort imm = Decoder.FetchWord();
            Registers.IP = Pop();
            Registers.SP += imm;
        };

        // 0xCD: INT imm8
        _opcodeTable[0xCD] = () =>
        {
            byte vector = Decoder.FetchByte();
            TriggerInterrupt(vector);
        };

        // 0xCE: INTO (Interrupt on Overflow)
        _opcodeTable[0xCE] = () =>
        {
            if (Registers.HasFlag(CpuFlags.Overflow))
                TriggerInterrupt(0x04);
        };

        // 0xCF: IRET
        _opcodeTable[0xCF] = () =>
        {
            Registers.IP = Pop();
            Registers.CS = Pop();
            Registers.UshortToFlags(Pop());
        };

        // -------------------------------------------------------------
        // CATEGORY C: Flag Directives
        // -------------------------------------------------------------
        _opcodeTable[0xF8] = () => Registers.SetFlag(CpuFlags.Carry, false); // CLC
        _opcodeTable[0xF9] = () => Registers.SetFlag(CpuFlags.Carry, true);  // STC
        _opcodeTable[0xFA] = () => Registers.SetFlag(CpuFlags.Interrupt, false); // CLI
        _opcodeTable[0xFB] = () => Registers.SetFlag(CpuFlags.Interrupt, true);  // STI
        _opcodeTable[0xFC] = () => Registers.SetFlag(CpuFlags.Direction, false); // CLD
        _opcodeTable[0xFD] = () => Registers.SetFlag(CpuFlags.Direction, true);  // STD

        // -------------------------------------------------------------
        // CATEGORY E: String Operations (MOVS, CMPS, SCAS, LODS, STOS)
        // -------------------------------------------------------------
        _opcodeTable[0xA4] = () => // MOVSB
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    ushort ds = _segmentOverride ?? Registers.DS;
                    uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                    uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                    Bus.WriteByte(dstAddr, Bus.ReadByte(srcAddr));
                    int step = Registers.HasFlag(CpuFlags.Direction) ? -1 : 1;
                    Registers.SI = (ushort)(Registers.SI + step);
                    Registers.DI = (ushort)(Registers.DI + step);
                    Registers.CX--;
                }
            }
            else
            {
                ushort ds = _segmentOverride ?? Registers.DS;
                uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                Bus.WriteByte(dstAddr, Bus.ReadByte(srcAddr));
                int step = Registers.HasFlag(CpuFlags.Direction) ? -1 : 1;
                Registers.SI = (ushort)(Registers.SI + step);
                Registers.DI = (ushort)(Registers.DI + step);
            }
        };

        _opcodeTable[0xA5] = () => // MOVSW
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    ushort ds = _segmentOverride ?? Registers.DS;
                    uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                    uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                    Bus.WriteWord(dstAddr, Bus.ReadWord(srcAddr));
                    int step = Registers.HasFlag(CpuFlags.Direction) ? -2 : 2;
                    Registers.SI = (ushort)(Registers.SI + step);
                    Registers.DI = (ushort)(Registers.DI + step);
                    Registers.CX--;
                }
            }
            else
            {
                ushort ds = _segmentOverride ?? Registers.DS;
                uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                Bus.WriteWord(dstAddr, Bus.ReadWord(srcAddr));
                int step = Registers.HasFlag(CpuFlags.Direction) ? -2 : 2;
                Registers.SI = (ushort)(Registers.SI + step);
                Registers.DI = (ushort)(Registers.DI + step);
            }
        };

        _opcodeTable[0xAA] = () => // STOSB
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                    Bus.WriteByte(dstAddr, Registers.AL);
                    int step = Registers.HasFlag(CpuFlags.Direction) ? -1 : 1;
                    Registers.DI = (ushort)(Registers.DI + step);
                    Registers.CX--;
                }
            }
            else
            {
                uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                Bus.WriteByte(dstAddr, Registers.AL);
                int step = Registers.HasFlag(CpuFlags.Direction) ? -1 : 1;
                Registers.DI = (ushort)(Registers.DI + step);
            }
        };

        _opcodeTable[0xAB] = () => // STOSW
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                    Bus.WriteWord(dstAddr, Registers.AX);
                    int step = Registers.HasFlag(CpuFlags.Direction) ? -2 : 2;
                    Registers.DI = (ushort)(Registers.DI + step);
                    Registers.CX--;
                }
            }
            else
            {
                uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
                Bus.WriteWord(dstAddr, Registers.AX);
                int step = Registers.HasFlag(CpuFlags.Direction) ? -2 : 2;
                Registers.DI = (ushort)(Registers.DI + step);
            }
        };

        _opcodeTable[0xAC] = () => // LODSB
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    ushort ds = _segmentOverride ?? Registers.DS;
                    uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                    Registers.AL = Bus.ReadByte(srcAddr);
                    int step = Registers.HasFlag(CpuFlags.Direction) ? -1 : 1;
                    Registers.SI = (ushort)(Registers.SI + step);
                    Registers.CX--;
                }
            }
            else
            {
                ushort ds = _segmentOverride ?? Registers.DS;
                uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                Registers.AL = Bus.ReadByte(srcAddr);
                int step = Registers.HasFlag(CpuFlags.Direction) ? -1 : 1;
                Registers.SI = (ushort)(Registers.SI + step);
            }
        };

        _opcodeTable[0xAD] = () => // LODSW
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    ushort ds = _segmentOverride ?? Registers.DS;
                    uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                    Registers.AX = Bus.ReadWord(srcAddr);
                    int step = Registers.HasFlag(CpuFlags.Direction) ? -2 : 2;
                    Registers.SI = (ushort)(Registers.SI + step);
                    Registers.CX--;
                }
            }
            else
            {
                ushort ds = _segmentOverride ?? Registers.DS;
                uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
                Registers.AX = Bus.ReadWord(srcAddr);
                int step = Registers.HasFlag(CpuFlags.Direction) ? -2 : 2;
                Registers.SI = (ushort)(Registers.SI + step);
            }
        };

        // -------------------------------------------------------------
        // CATEGORY F: I/O Operations
        // -------------------------------------------------------------
        _opcodeTable[0xE4] = () => Registers.AL = Bus.InPort(Decoder.FetchByte()); // IN AL, imm8
        _opcodeTable[0xE5] = () => // IN AX, imm8
        {
            byte port = Decoder.FetchByte();
            Registers.AL = Bus.InPort(port);
            Registers.AH = Bus.InPort((ushort)(port + 1));
        };
        _opcodeTable[0xE6] = () => Bus.OutPort(Decoder.FetchByte(), Registers.AL); // OUT imm8, AL
        _opcodeTable[0xEC] = () => Registers.AL = Bus.InPort(Registers.DX); // IN AL, DX
        _opcodeTable[0xEE] = () => Bus.OutPort(Registers.DX, Registers.AL); // OUT DX, AL

        // 0x8A: MOV r8, r/m8
        _opcodeTable[0x8A] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            Registers.SetRegister8(modrm.Reg, rm.Value);
        };

        // 0x8E: MOV Sreg, r/m16
        _opcodeTable[0x8E] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            Registers.SetSegment(modrm.Reg & 0x03, rm.Value);
        };

        // 0x8C: MOV r/m16, Sreg
        _opcodeTable[0x8C] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            ushort segVal = Registers.GetSegment(modrm.Reg & 0x03);
            if (modrm.Mod == 3)
            {
                Registers.SetRegister16(modrm.RM, segVal);
            }
            else
            {
                ushort offset = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg);
                Bus.WriteWord(InstructionDecoder.CalculatePhysicalAddress(seg, offset), segVal);
            }
        };

        // 0xC6: MOV r/m8, imm8
        _opcodeTable[0xC6] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte imm = Decoder.FetchByte();
            rm.WriteBack(imm);
        };

        // 0xC7: MOV r/m16, imm16
        _opcodeTable[0xC7] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort imm = Decoder.FetchWord();
            rm.WriteBack(imm);
        };

        // 0xA0: MOV AL, [moffs8]
        _opcodeTable[0xA0] = () =>
        {
            ushort offset = Decoder.FetchWord();
            ushort seg = _segmentOverride ?? Registers.DS;
            Registers.AL = Bus.ReadByte(InstructionDecoder.CalculatePhysicalAddress(seg, offset));
        };

        // 0xA1: MOV AX, [moffs16]
        _opcodeTable[0xA1] = () =>
        {
            ushort offset = Decoder.FetchWord();
            ushort seg = _segmentOverride ?? Registers.DS;
            Registers.AX = Bus.ReadWord(InstructionDecoder.CalculatePhysicalAddress(seg, offset));
        };

        // 0xA2: MOV [moffs8], AL
        _opcodeTable[0xA2] = () =>
        {
            ushort offset = Decoder.FetchWord();
            ushort seg = _segmentOverride ?? Registers.DS;
            Bus.WriteByte(InstructionDecoder.CalculatePhysicalAddress(seg, offset), Registers.AL);
        };

        // 0xA3: MOV [moffs16], AX
        _opcodeTable[0xA3] = () =>
        {
            ushort offset = Decoder.FetchWord();
            ushort seg = _segmentOverride ?? Registers.DS;
            Bus.WriteWord(InstructionDecoder.CalculatePhysicalAddress(seg, offset), Registers.AX);
        };

        // -------------------------------------------------------------
        // CATEGORY G: BCD / ASCII Adjust
        // -------------------------------------------------------------

        // 0x27: DAA — Decimal Adjust AL after Addition
        _opcodeTable[0x27] = () =>
        {
            byte al = Registers.AL;
            bool oldCF = Registers.HasFlag(CpuFlags.Carry);
            bool oldAF = Registers.HasFlag(CpuFlags.Auxiliary);
            if ((al & 0x0F) > 9 || oldAF)
            {
                Registers.AL += 6;
                Registers.SetFlag(CpuFlags.Auxiliary, true);
            }
            else
                Registers.SetFlag(CpuFlags.Auxiliary, false);
            if (al > 0x99 || oldCF)
            {
                Registers.AL += 0x60;
                Registers.SetFlag(CpuFlags.Carry, true);
            }
            else
                Registers.SetFlag(CpuFlags.Carry, false);
            byte res = Registers.AL;
            Registers.SetFlag(CpuFlags.Zero, res == 0);
            Registers.SetFlag(CpuFlags.Sign, (res & 0x80) != 0);
            Registers.SetFlag(CpuFlags.Parity, CalculateParity8(res));
        };

        // 0x2F: DAS — Decimal Adjust AL after Subtraction
        _opcodeTable[0x2F] = () =>
        {
            byte al = Registers.AL;
            bool oldCF = Registers.HasFlag(CpuFlags.Carry);
            bool oldAF = Registers.HasFlag(CpuFlags.Auxiliary);
            if ((al & 0x0F) > 9 || oldAF)
            {
                Registers.AL -= 6;
                Registers.SetFlag(CpuFlags.Auxiliary, true);
            }
            else
                Registers.SetFlag(CpuFlags.Auxiliary, false);
            if (al > 0x99 || oldCF)
            {
                Registers.AL -= 0x60;
                Registers.SetFlag(CpuFlags.Carry, true);
            }
            else
                Registers.SetFlag(CpuFlags.Carry, false);
            byte res = Registers.AL;
            Registers.SetFlag(CpuFlags.Zero, res == 0);
            Registers.SetFlag(CpuFlags.Sign, (res & 0x80) != 0);
            Registers.SetFlag(CpuFlags.Parity, CalculateParity8(res));
        };

        // 0x37: AAA — ASCII Adjust AL after Addition
        _opcodeTable[0x37] = () =>
        {
            if ((Registers.AL & 0x0F) > 9 || Registers.HasFlag(CpuFlags.Auxiliary))
            {
                Registers.AL += 6;
                Registers.AH++;
                Registers.SetFlag(CpuFlags.Auxiliary, true);
                Registers.SetFlag(CpuFlags.Carry, true);
            }
            else
            {
                Registers.SetFlag(CpuFlags.Auxiliary, false);
                Registers.SetFlag(CpuFlags.Carry, false);
            }
            Registers.AL &= 0x0F;
        };

        // 0x3F: AAS — ASCII Adjust AL after Subtraction
        _opcodeTable[0x3F] = () =>
        {
            if ((Registers.AL & 0x0F) > 9 || Registers.HasFlag(CpuFlags.Auxiliary))
            {
                Registers.AL -= 6;
                Registers.AH--;
                Registers.SetFlag(CpuFlags.Auxiliary, true);
                Registers.SetFlag(CpuFlags.Carry, true);
            }
            else
            {
                Registers.SetFlag(CpuFlags.Auxiliary, false);
                Registers.SetFlag(CpuFlags.Carry, false);
            }
            Registers.AL &= 0x0F;
        };

        // 0xD4: AAM — ASCII Adjust AX After Multiply
        // Encoding: D4 <base>  (base is almost always 0x0A)
        _opcodeTable[0xD4] = () =>
        {
            byte base_ = Decoder.FetchByte(); // always 0x0A on real hardware
            if (base_ == 0) { TriggerInterrupt(0); return; } // divide-by-zero
            Registers.AH = (byte)(Registers.AL / base_);
            Registers.AL = (byte)(Registers.AL % base_);
            byte res = Registers.AL;
            Registers.SetFlag(CpuFlags.Zero, res == 0);
            Registers.SetFlag(CpuFlags.Sign, (res & 0x80) != 0);
            Registers.SetFlag(CpuFlags.Parity, CalculateParity8(res));
        };

        // 0xD5: AAD — ASCII Adjust AX Before Division
        // Encoding: D5 <base>  (base is almost always 0x0A)
        _opcodeTable[0xD5] = () =>
        {
            byte base_ = Decoder.FetchByte();
            Registers.AL = (byte)(Registers.AH * base_ + Registers.AL);
            Registers.AH = 0;
            byte res = Registers.AL;
            Registers.SetFlag(CpuFlags.Zero, res == 0);
            Registers.SetFlag(CpuFlags.Sign, (res & 0x80) != 0);
            Registers.SetFlag(CpuFlags.Parity, CalculateParity8(res));
        };

        // 0xD7: XLAT — Table Look-up: AL = [DS:BX + AL]
        _opcodeTable[0xD7] = () =>
        {
            ushort seg = _segmentOverride ?? Registers.DS;
            uint addr = InstructionDecoder.CalculatePhysicalAddress(seg, (ushort)(Registers.BX + Registers.AL));
            Registers.AL = Bus.ReadByte(addr);
        };

        // -------------------------------------------------------------
        // I/O word variants
        // -------------------------------------------------------------
        // 0xE7: OUT imm8, AX
        _opcodeTable[0xE7] = () =>
        {
            byte port = Decoder.FetchByte();
            Bus.OutPort(port, Registers.AL);
            Bus.OutPort((ushort)(port + 1), Registers.AH);
        };
        // 0xED: IN AX, DX
        _opcodeTable[0xED] = () =>
        {
            Registers.AL = Bus.InPort(Registers.DX);
            Registers.AH = Bus.InPort((ushort)(Registers.DX + 1));
        };
        // 0xEF: OUT DX, AX
        _opcodeTable[0xEF] = () =>
        {
            Bus.OutPort(Registers.DX, Registers.AL);
            Bus.OutPort((ushort)(Registers.DX + 1), Registers.AH);
        };

        // -------------------------------------------------------------
        // 0x8D: LEA r16, m16
        // -------------------------------------------------------------
        _opcodeTable[0x8D] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            ushort ea = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out _);
            Registers.SetRegister16(modrm.Reg, ea);
        };

        // -------------------------------------------------------------
        // 0xC4: LES r16, m16:16   0xC5: LDS r16, m16:16
        // -------------------------------------------------------------
        _opcodeTable[0xC4] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            ushort ea = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg);
            uint ptr = InstructionDecoder.CalculatePhysicalAddress(seg, ea);
            Registers.SetRegister16(modrm.Reg, Bus.ReadWord(ptr));
            Registers.ES = Bus.ReadWord(ptr + 2);
        };
        _opcodeTable[0xC5] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            ushort ea = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg);
            uint ptr = InstructionDecoder.CalculatePhysicalAddress(seg, ea);
            Registers.SetRegister16(modrm.Reg, Bus.ReadWord(ptr));
            Registers.DS = Bus.ReadWord(ptr + 2);
        };

        // -------------------------------------------------------------
        // 0xCA: RETF imm16   0xCB: RETF
        // -------------------------------------------------------------
        _opcodeTable[0xCB] = () =>
        {
            Registers.IP = Pop();
            Registers.CS = Pop();
        };
        _opcodeTable[0xCA] = () =>
        {
            ushort imm = Decoder.FetchWord();
            Registers.IP = Pop();
            Registers.CS = Pop();
            Registers.SP += imm;
        };

        // -------------------------------------------------------------
        // 0x9E: SAHF   0x9F: LAHF
        // -------------------------------------------------------------
        _opcodeTable[0x9E] = () => // SAHF — store AH into flags low byte
        {
            ushort flags = Registers.FlagsToUshort();
            flags = (ushort)((flags & 0xFF00) | Registers.AH);
            Registers.UshortToFlags(flags);
        };
        _opcodeTable[0x9F] = () => // LAHF — load flags low byte into AH
        {
            Registers.AH = (byte)(Registers.FlagsToUshort() & 0xFF);
        };

        // -------------------------------------------------------------
        // 0x9B: WAIT  (no FPU — no-op)
        // 0xF0: LOCK prefix  (single-processor — no-op)
        // 0xF1: undefined / ICEBP — treat as no-op
        // -------------------------------------------------------------
        _opcodeTable[0x9B] = () => { }; // WAIT
        _opcodeTable[0xF0] = () => { }; // LOCK prefix
        _opcodeTable[0xF1] = () => { }; // undefined

        // -------------------------------------------------------------
        // 0xF5: CMC — Complement Carry Flag
        // -------------------------------------------------------------
        _opcodeTable[0xF5] = () =>
        {
            Registers.SetFlag(CpuFlags.Carry, !Registers.HasFlag(CpuFlags.Carry));
        };

        // -------------------------------------------------------------
        // String ops: CMPSB/W, SCASB/W
        // -------------------------------------------------------------
        _opcodeTable[0xA6] = () => // CMPSB
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    StringCmps(1);
                    Registers.CX--;
                    bool zf = Registers.HasFlag(CpuFlags.Zero);
                    if ((_repPrefix == 0xF3 && !zf) || (_repPrefix == 0xF2 && zf))
                        break;
                }
            }
            else
            {
                StringCmps(1);
            }
        };

        _opcodeTable[0xA7] = () => // CMPSW
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    StringCmps(2);
                    Registers.CX--;
                    bool zf = Registers.HasFlag(CpuFlags.Zero);
                    if ((_repPrefix == 0xF3 && !zf) || (_repPrefix == 0xF2 && zf))
                        break;
                }
            }
            else
            {
                StringCmps(2);
            }
        };

        _opcodeTable[0xAE] = () => // SCASB
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    StringScas(1);
                    Registers.CX--;
                    bool zf = Registers.HasFlag(CpuFlags.Zero);
                    if ((_repPrefix == 0xF3 && !zf) || (_repPrefix == 0xF2 && zf))
                        break;
                }
            }
            else
            {
                StringScas(1);
            }
        };

        _opcodeTable[0xAF] = () => // SCASW
        {
            if (_repPrefix.HasValue)
            {
                while (Registers.CX != 0)
                {
                    StringScas(2);
                    Registers.CX--;
                    bool zf = Registers.HasFlag(CpuFlags.Zero);
                    if ((_repPrefix == 0xF3 && !zf) || (_repPrefix == 0xF2 && zf))
                        break;
                }
            }
            else
            {
                StringScas(2);
            }
        };
    }

    private static bool CalculateParity8(byte value)
    {
        value ^= (byte)(value >> 4);
        value ^= (byte)(value >> 2);
        value ^= (byte)(value >> 1);
        return (value & 1) == 0; // even parity = true
    }

    private void StringMovs(int size)
    {
        ushort ds = _segmentOverride ?? Registers.DS;
        uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
        uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);

        if (size == 1)
        {
            Bus.WriteByte(dstAddr, Bus.ReadByte(srcAddr));
        }
        else
        {
            Bus.WriteWord(dstAddr, Bus.ReadWord(srcAddr));
        }

        int step = Registers.HasFlag(CpuFlags.Direction) ? -size : size;
        Registers.SI = (ushort)(Registers.SI + step);
        Registers.DI = (ushort)(Registers.DI + step);
    }

    private void StringStos(int size)
    {
        uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
        if (size == 1)
        {
            Bus.WriteByte(dstAddr, Registers.AL);
        }
        else
        {
            Bus.WriteWord(dstAddr, Registers.AX);
        }

        int step = Registers.HasFlag(CpuFlags.Direction) ? -size : size;
        Registers.DI = (ushort)(Registers.DI + step);
    }

    private void StringLods(int size)
    {
        ushort ds = _segmentOverride ?? Registers.DS;
        uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
        if (size == 1)
        {
            Registers.AL = Bus.ReadByte(srcAddr);
        }
        else
        {
            Registers.AX = Bus.ReadWord(srcAddr);
        }

        int step = Registers.HasFlag(CpuFlags.Direction) ? -size : size;
        Registers.SI = (ushort)(Registers.SI + step);
    }

    private void StringCmps(int size)
    {
        ushort ds = _segmentOverride ?? Registers.DS;
        uint srcAddr = InstructionDecoder.CalculatePhysicalAddress(ds, Registers.SI);
        uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
        int step = Registers.HasFlag(CpuFlags.Direction) ? -size : size;

        if (size == 1)
            Alu.Sub8(Registers, Bus.ReadByte(srcAddr), Bus.ReadByte(dstAddr));
        else
            Alu.Sub16(Registers, Bus.ReadWord(srcAddr), Bus.ReadWord(dstAddr));

        Registers.SI = (ushort)(Registers.SI + step);
        Registers.DI = (ushort)(Registers.DI + step);
    }

    private void StringScas(int size)
    {
        uint dstAddr = InstructionDecoder.CalculatePhysicalAddress(Registers.ES, Registers.DI);
        int step = Registers.HasFlag(CpuFlags.Direction) ? -size : size;

        if (size == 1)
            Alu.Sub8(Registers, Registers.AL, Bus.ReadByte(dstAddr));
        else
            Alu.Sub16(Registers, Registers.AX, Bus.ReadWord(dstAddr));

        Registers.DI = (ushort)(Registers.DI + step);
    }
}
