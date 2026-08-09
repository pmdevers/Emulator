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
        RegisterArithmeticGroup(0x00, (r, d, s) => Alu.Add8(r, d, s), (r, d, s) => Alu.Add16(r, d, s));
        // 0x08 - 0x0D: OR
        RegisterArithmeticGroup(0x08, (r, d, s) => Alu.Or8(r, d, s), (r, d, s) => Alu.Or16(r, d, s));
        // 0x10 - 0x15: ADC
        RegisterArithmeticGroup(0x10, (r, d, s) => Alu.Add8(r, d, s, carryIn: true), (r, d, s) => Alu.Add16(r, d, s, carryIn: true));
        // 0x18 - 0x1D: SBB
        RegisterArithmeticGroup(0x18, (r, d, s) => Alu.Sub8(r, d, s, borrowIn: true), (r, d, s) => Alu.Sub16(r, d, s, borrowIn: true));
        // 0x20 - 0x25: AND
        RegisterArithmeticGroup(0x20, (r, d, s) => Alu.And8(r, d, s), (r, d, s) => Alu.And16(r, d, s));
        // 0x28 - 0x2D: SUB
        RegisterArithmeticGroup(0x28, (r, d, s) => Alu.Sub8(r, d, s), (r, d, s) => Alu.Sub16(r, d, s));
        // 0x30 - 0x35: XOR
        RegisterArithmeticGroup(0x30, (r, d, s) => Alu.Xor8(r, d, s), (r, d, s) => Alu.Xor16(r, d, s));
        // 0x38 - 0x3D: CMP
        RegisterArithmeticGroup(0x38, (r, d, s) => { Alu.Sub8(r, d, s); return d; }, (r, d, s) => { Alu.Sub16(r, d, s); return d; });

        // TEST r/m, r
        _opcodeTable[0x84] = () => ExecuteTest8();
        _opcodeTable[0x85] = () => ExecuteTest16();

        // -------------------------------------------------------------
        // GROUP OPCODES (0x80-0x83, 0xD0-0xD3, 0xF6-0xF7, 0xFE-0xFF)
        // -------------------------------------------------------------
        _opcodeTable[0x80] = () => ExecuteGroup1(is16Bit: false, signExtend: false);
        _opcodeTable[0x81] = () => ExecuteGroup1(is16Bit: true, signExtend: false);
        _opcodeTable[0x82] = () => ExecuteGroup1(is16Bit: false, signExtend: false);
        _opcodeTable[0x83] = () => ExecuteGroup1(is16Bit: true, signExtend: true);

        _opcodeTable[0xD0] = () => ExecuteGroup2(is16Bit: false, count: 1);
        _opcodeTable[0xD1] = () => ExecuteGroup2(is16Bit: true, count: 1);
        _opcodeTable[0xD2] = () => ExecuteGroup2(is16Bit: false, count: Registers.CL);
        _opcodeTable[0xD3] = () => ExecuteGroup2(is16Bit: true, count: Registers.CL);

        _opcodeTable[0xF6] = () => ExecuteGroup3(is16Bit: false);
        _opcodeTable[0xF7] = () => ExecuteGroup3(is16Bit: true);

        _opcodeTable[0xFE] = () => ExecuteGroup4();
        _opcodeTable[0xFF] = () => ExecuteGroup5();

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
                bool oldCF = Registers.HasFlag(CpuFlags.Carry);
                Registers.SetRegister16(reg, Alu.Sub16(Registers, Registers.GetRegister16(reg), 1));
                Registers.SetFlag(CpuFlags.Carry, oldCF);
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

        // -------------------------------------------------------------
        // CATEGORY B: Conditional Jumps (Jcc - 0x70 to 0x7F)
        // -------------------------------------------------------------
        BindJcc(0x70, CpuFlags.Overflow, true);   // JO
        BindJcc(0x71, CpuFlags.Overflow, false);  // JNO
        BindJcc(0x72, CpuFlags.Carry, true);      // JC / JB / JNAE
        BindJcc(0x73, CpuFlags.Carry, false);     // JNC / JAE / JNB
        BindJcc(0x74, CpuFlags.Zero, true);       // JZ / JE
        BindJcc(0x75, CpuFlags.Zero, false);      // JNZ / JNE
        BindJcc(0x78, CpuFlags.Sign, true);       // JS
        BindJcc(0x79, CpuFlags.Sign, false);      // JNS
        BindJcc(0x7A, CpuFlags.Parity, true);     // JP / JPE
        BindJcc(0x7B, CpuFlags.Parity, false);    // JNP / SPO

        // 0xE0: LOOPNZ, 0xE1: LOOPZ, 0xE2: LOOP, 0xE3: JCXZ
        _opcodeTable[0xE0] = () => ExecuteLoop(Registers.CX != 0 && !Registers.HasFlag(CpuFlags.Zero));
        _opcodeTable[0xE1] = () => ExecuteLoop(Registers.CX != 0 && Registers.HasFlag(CpuFlags.Zero));
        _opcodeTable[0xE2] = () => ExecuteLoop(Registers.CX != 0);
        _opcodeTable[0xE3] = () => ExecuteLoop(Registers.CX == 0, decrementCx: false);

        // -------------------------------------------------------------
        // CATEGORY B: Calls & Returns
        // -------------------------------------------------------------
        _opcodeTable[0xE8] = () => // CALL near rel16
        {
            short offset = (short)Decoder.FetchWord();
            Push(Registers.IP);
            Registers.IP = (ushort)(Registers.IP + offset);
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
        _opcodeTable[0xA4] = () => ExecuteStringOp(1, () => StringMovs(1), checkZeroFlag: false); // MOVSB
        _opcodeTable[0xA5] = () => ExecuteStringOp(2, () => StringMovs(2), checkZeroFlag: false); // MOVSW
        _opcodeTable[0xAA] = () => ExecuteStringOp(1, () => StringStos(1), checkZeroFlag: false); // STOSB
        _opcodeTable[0xAB] = () => ExecuteStringOp(2, () => StringStos(2), checkZeroFlag: false); // STOSW
        _opcodeTable[0xAC] = () => ExecuteStringOp(1, () => StringLods(1), checkZeroFlag: false); // LODSB
        _opcodeTable[0xAD] = () => ExecuteStringOp(2, () => StringLods(2), checkZeroFlag: false); // LODSW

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
    }

    private void RegisterArithmeticGroup(
        byte baseOpcode,
        Func<Registers, byte, byte, byte> op8,
        Func<Registers, ushort, ushort, ushort> op16)
    {
        // 0x00: op r/m8, r8
        _opcodeTable[baseOpcode] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte src = Registers.GetRegister8(modrm.Reg);
            rm.WriteBack(op8(Registers, rm.Value, src));
        };

        // 0x01: op r/m16, r16
        _opcodeTable[baseOpcode + 1] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort src = Registers.GetRegister16(modrm.Reg);
            rm.WriteBack(op16(Registers, rm.Value, src));
        };

        // 0x02: op r8, r/m8
        _opcodeTable[baseOpcode + 2] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            byte dst = Registers.GetRegister8(modrm.Reg);
            Registers.SetRegister8(modrm.Reg, op8(Registers, dst, rm.Value));
        };

        // 0x03: op r16, r/m16
        _opcodeTable[baseOpcode + 3] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort dst = Registers.GetRegister16(modrm.Reg);
            Registers.SetRegister16(modrm.Reg, op16(Registers, dst, rm.Value));
        };

        // 0x04: op AL, imm8
        _opcodeTable[baseOpcode + 4] = () => Registers.AL = op8(Registers, Registers.AL, Decoder.FetchByte());

        // 0x05: op AX, imm16
        _opcodeTable[baseOpcode + 5] = () => Registers.AX = op16(Registers, Registers.AX, Decoder.FetchWord());
    }

    private void ExecuteGroup1(bool is16Bit, bool signExtend)
    {
        var modrm = new ModRM(Decoder.FetchByte());
        if (!is16Bit)
        {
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
                7 => ExecuteCmpReturn(rm.Value, imm),
                _ => rm.Value
            });
        }
        else
        {
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            ushort imm = signExtend ? (ushort)(sbyte)Decoder.FetchByte() : Decoder.FetchWord();
            rm.WriteBack(modrm.Reg switch
            {
                0 => Alu.Add16(Registers, rm.Value, imm),
                1 => Alu.Or16(Registers, rm.Value, imm),
                2 => Alu.Add16(Registers, rm.Value, imm, carryIn: true),
                3 => Alu.Sub16(Registers, rm.Value, imm, borrowIn: true),
                4 => Alu.And16(Registers, rm.Value, imm),
                5 => Alu.Sub16(Registers, rm.Value, imm),
                6 => Alu.Xor16(Registers, rm.Value, imm),
                7 => ExecuteCmp16Return(rm.Value, imm),
                _ => rm.Value
            });
        }

        byte ExecuteCmpReturn(byte d, byte s) { Alu.Sub8(Registers, d, s); return d; }
        ushort ExecuteCmp16Return(ushort d, ushort s) { Alu.Sub16(Registers, d, s); return d; }
    }

    private void ExecuteGroup2(bool is16Bit, int count)
    {
        var modrm = new ModRM(Decoder.FetchByte());
        if (!is16Bit)
        {
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            rm.WriteBack(modrm.Reg switch
            {
                4 => Alu.ShiftLeft8(Registers, rm.Value, count),  // SHL / SAL
                5 => Alu.ShiftRight8(Registers, rm.Value, count), // SHR
                _ => rm.Value
            });
        }
        else
        {
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            rm.WriteBack(modrm.Reg switch
            {
                4 => Alu.ShiftLeft16(Registers, rm.Value, count),  // SHL / SAL
                5 => Alu.ShiftRight16(Registers, rm.Value, count), // SHR
                _ => rm.Value
            });
        }
    }

    private void ExecuteGroup3(bool is16Bit)
    {
        var modrm = new ModRM(Decoder.FetchByte());
        if (!is16Bit)
        {
            var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
            switch (modrm.Reg)
            {
                case 0: // TEST r/m8, imm8
                    Alu.And8(Registers, rm.Value, Decoder.FetchByte());
                    break;
                case 2: // NOT r/m8
                    rm.WriteBack((byte)~rm.Value);
                    break;
                case 3: // NEG r/m8
                    rm.WriteBack(Alu.Sub8(Registers, 0, rm.Value));
                    break;
            }
        }
        else
        {
            var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
            switch (modrm.Reg)
            {
                case 0: // TEST r/m16, imm16
                    Alu.And16(Registers, rm.Value, Decoder.FetchWord());
                    break;
                case 2: // NOT r/m16
                    rm.WriteBack((ushort)~rm.Value);
                    break;
                case 3: // NEG r/m16
                    rm.WriteBack(Alu.Sub16(Registers, 0, rm.Value));
                    break;
            }
        }
    }

    private void ExecuteGroup4()
    {
        var modrm = new ModRM(Decoder.FetchByte());
        var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
        bool oldCF = Registers.HasFlag(CpuFlags.Carry);
        if (modrm.Reg == 0) rm.WriteBack(Alu.Add8(Registers, rm.Value, 1)); // INC r/m8
        if (modrm.Reg == 1) rm.WriteBack(Alu.Sub8(Registers, rm.Value, 1)); // DEC r/m8
        Registers.SetFlag(CpuFlags.Carry, oldCF);
    }

    private void ExecuteGroup5()
    {
        var modrm = new ModRM(Decoder.FetchByte());
        var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
        switch (modrm.Reg)
        {
            case 0: // INC r/m16
                bool oldCF1 = Registers.HasFlag(CpuFlags.Carry);
                rm.WriteBack(Alu.Add16(Registers, rm.Value, 1));
                Registers.SetFlag(CpuFlags.Carry, oldCF1);
                break;
            case 1: // DEC r/m16
                bool oldCF2 = Registers.HasFlag(CpuFlags.Carry);
                rm.WriteBack(Alu.Sub16(Registers, rm.Value, 1));
                Registers.SetFlag(CpuFlags.Carry, oldCF2);
                break;
            case 2: // CALL near r/m16
                Push(Registers.IP);
                Registers.IP = rm.Value;
                break;
            case 4: // JMP near r/m16
                Registers.IP = rm.Value;
                break;
            case 6: // PUSH r/m16
                Push(rm.Value);
                break;
        }
    }

    private void ExecuteTest8()
    {
        var modrm = new ModRM(Decoder.FetchByte());
        var rm = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride);
        Alu.And8(Registers, rm.Value, Registers.GetRegister8(modrm.Reg));
    }

    private void ExecuteTest16()
    {
        var modrm = new ModRM(Decoder.FetchByte());
        var rm = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride);
        Alu.And16(Registers, rm.Value, Registers.GetRegister16(modrm.Reg));
    }

    private void BindJcc(byte opcode, CpuFlags flag, bool expected)
    {
        _opcodeTable[opcode] = () =>
        {
            sbyte offset = (sbyte)Decoder.FetchByte();
            if (Registers.HasFlag(flag) == expected)
            {
                Registers.IP = (ushort)(Registers.IP + offset);
            }
        };
    }

    private void ExecuteLoop(bool condition, bool decrementCx = true)
    {
        sbyte offset = (sbyte)Decoder.FetchByte();
        if (decrementCx) Registers.CX--;
        if (condition)
        {
            Registers.IP = (ushort)(Registers.IP + offset);
        }
    }

    private void ExecuteStringOp(int size, Action opAction, bool checkZeroFlag)
    {
        if (_repPrefix.HasValue)
        {
            while (Registers.CX != 0)
            {
                opAction();
                Registers.CX--;
                if (checkZeroFlag)
                {
                    bool zf = Registers.HasFlag(CpuFlags.Zero);
                    if ((_repPrefix == 0xF3 && !zf) || (_repPrefix == 0xF2 && zf)) break;
                }
            }
        }
        else
        {
            opAction();
        }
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
}
