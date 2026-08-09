namespace Emulator.System._8088;

public partial class CPU
{
    private readonly Dictionary<byte, Func<bool>> _interruptHandlers = [];
    public Registers Registers { get; } = new();
    public IBus Bus { get; }
    public InstructionDecoder Decoder { get; }

    public bool IsHalted { get; set; }
    public ulong CycleCount { get; private set; }

    private ushort? _segmentOverride;
    private readonly Action[] _opcodeTable = new Action[256];

    // Thread-safe hardware interrupt request queue
    private readonly Queue<byte> _pendingInterrupts = new();
    private readonly Lock _interruptLock = new();

    public CPU(IBus bus)
    {
        Bus = bus;
        Decoder = new InstructionDecoder(Registers, Bus);
        InitializeOpcodeTable();
        PopulateExtendedOpcodes();
    }

    /// <summary>
    /// Queues a hardware interrupt request safely from any thread.
    /// It will be delivered between instructions when the IF flag permits.
    /// </summary>
    public void RequestInterrupt(byte vector)
    {
        lock (_interruptLock)
            _pendingInterrupts.Enqueue(vector);
    }

    /// <summary>
    /// Starts the CPU execution loop on a background thread.
    /// <paramref name="onStep"/> is called before each instruction (e.g. to record display state).
    /// <paramref name="shouldStop"/> is polled each step; returning true halts the loop.
    /// </summary>
    public Thread StartAsync(Action? onStep = null, Func<bool>? shouldStop = null)
    {
        var thread = new Thread(() =>
        {
            while (!IsHalted && (shouldStop == null || !shouldStop()))
            {
                onStep?.Invoke();
                Step();
            }
        })
        { IsBackground = true, Name = "CPU" };

        thread.Start();
        return thread;
    }

    public void Step()
    {
        if (IsHalted)
            return;

        // Deliver one pending hardware interrupt if interrupts are enabled
        if (Registers.HasFlag(CpuFlags.Interrupt))
        {
            byte vector;
            bool hasPending;
            lock (_interruptLock)
                hasPending = _pendingInterrupts.TryDequeue(out vector);
            if (hasPending)
            {
                TriggerInterrupt(vector);
                return;
            }
        }
        else
        {
            // Still drain the queue even when IF=0 so it doesn't grow unbounded,
            // but don't deliver the interrupt.
            lock (_interruptLock)
                _pendingInterrupts.Clear();
        }

        _segmentOverride = null;
        _repPrefix = null;
        bool prefixActive = true;

        while (prefixActive)
        {
            byte opcode = Decoder.FetchByte();

            switch (opcode)
            {
                case 0x26:
                    _segmentOverride = Registers.ES; // ES segment override
                    break;
                case 0x2E:
                    _segmentOverride = Registers.CS; // CS segment override
                    break;
                case 0x36:
                    _segmentOverride = Registers.SS; // SS segment override
                    break;
                case 0x3E:
                    _segmentOverride = Registers.DS; // DS segment override
                    break;
                case 0x64: // FS segment override (386+, no-op on 8088)
                    break;
                case 0x65: // GS segment override (386+, no-op on 8088)
                    break;
                case 0xF2:
                    _repPrefix = 0xF2; // REPNE / REPNZ prefix
                    break;
                case 0xF3:
                    _repPrefix = 0xF3; // REP / REPE / REPZ prefix
                    break;
                default:
                    prefixActive = false;
                    ExecuteOpcode(opcode);
                    break;
            }
        }
    }

    public void RegisterInterruptHandler(byte vector, Func<bool> handler)
    {
        _interruptHandlers[vector] = handler;
    }

    public void TriggerInterrupt(byte interruptr)
    {
        if (_interruptHandlers.TryGetValue(interruptr, out var handler) && handler.Invoke())
        {
            return;
        }

        Push(Registers.FlagsToUshort());
        Push(Registers.CS);
        Push(Registers.IP);

        // Clear the Trap Flag and Interrupt Flag
        Registers.SetFlag(CpuFlags.Interrupt, false);
        Registers.SetFlag(CpuFlags.Trap, false);

        uint interruptVectorAddress = (uint)interruptr * 4;
        Registers.IP = Bus.ReadWord(interruptVectorAddress);
        Registers.CS = Bus.ReadWord(interruptVectorAddress + 2);
    }

    public void Push(ushort value)
    {
        Registers.SP -= 2;
        uint address = InstructionDecoder.CalculatePhysicalAddress(Registers.SS, Registers.SP);
        Bus.WriteWord(address, value);
    }

    public ushort Pop()
    {
        uint address = InstructionDecoder.CalculatePhysicalAddress(Registers.SS, Registers.SP);
        ushort value = Bus.ReadWord(address);
        Registers.SP += 2;
        return value;
    }

    private void ExecuteOpcode(ushort opcode)
    {
        Action handler = _opcodeTable[opcode]
            ?? throw Error.OpCodeNotImplemented(opcode);

        handler.Invoke();
    }


    private void InitializeOpcodeTable()
    {
        // 0x90: NOP
        _opcodeTable[0x90] = () => { CycleCount += 3; };

        // 0x84: TEST r/m8, r8
        _opcodeTable[0x84] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            byte rmVal = Decoder.GetRM8(modrm, Registers, Bus, _segmentOverride).Value;
            byte regVal = Registers.GetRegister8(modrm.Reg);
            UpdateTestFlags8((byte)(rmVal & regVal));
        };

        // 0x85: TEST r/m16, r16
        _opcodeTable[0x85] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            ushort rmVal = Decoder.GetRM16(modrm, Registers, Bus, _segmentOverride).Value;
            ushort regVal = Registers.GetRegister16(modrm.Reg);
            UpdateTestFlags16((ushort)(rmVal & regVal));
        };

        // 0x88: MOV r/m8, r8
        _opcodeTable[0x88] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            byte val = Registers.GetRegister8(modrm.Reg);
            if (modrm.Mod == 3)
            {
                Registers.SetRegister8(modrm.RM, val);
            }
            else
            {
                ushort offset = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg);
                Bus.WriteByte(InstructionDecoder.CalculatePhysicalAddress(seg, offset), val);
            }
        };

        // 0x89: MOV r/m16, r16
        _opcodeTable[0x89] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            ushort val = Registers.GetRegister16(modrm.Reg);
            if (modrm.Mod == 3)
            {
                Registers.SetRegister16(modrm.RM, val);
            }
            else
            {
                ushort offset = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg);
                Bus.WriteWord(InstructionDecoder.CalculatePhysicalAddress(seg, offset), val);
            }
        };

        // 0x8B: MOV r16, r/m16
        _opcodeTable[0x8B] = () =>
        {
            var modrm = new ModRM(Decoder.FetchByte());
            if (modrm.Mod == 3)
            {
                Registers.SetRegister16(modrm.Reg, Registers.GetRegister16(modrm.RM));
            }
            else
            {
                ushort offset = Decoder.ResolveEffectiveAddress(modrm, _segmentOverride, out var seg);
                ushort val = Bus.ReadWord(InstructionDecoder.CalculatePhysicalAddress(seg, offset));
                Registers.SetRegister16(modrm.Reg, val);
            }
        };

        // 0xB8 to 0xBF: MOV r16, imm16
        for (int i = 0; i < 8; i++)
        {
            int regIndex = i;
            _opcodeTable[0xB8 + i] = () =>
            {
                ushort imm = Decoder.FetchWord();
                Registers.SetRegister16(regIndex, imm);
            };
        }

        // 0x05: ADD AX, imm16
        _opcodeTable[0x05] = () =>
        {
            ushort val = Decoder.FetchWord();
            Registers.AX = ExecuteAdd16(Registers.AX, val);
        };

        // 0xA8: TEST AL, imm8
        _opcodeTable[0xA8] = () =>
        {
            byte imm = Decoder.FetchByte();
            UpdateTestFlags8((byte)(Registers.AL & imm));
        };

        // 0xA9: TEST AX, imm16
        _opcodeTable[0xA9] = () =>
        {
            ushort imm = Decoder.FetchWord();
            UpdateTestFlags16((ushort)(Registers.AX & imm));
        };


        // 0xE9: JMP near rel16
        _opcodeTable[0xE9] = () =>
        {
            short rel = (short)Decoder.FetchWord();
            Registers.IP = (ushort)(Registers.IP + rel);
        };

        // 0xEB: JMP short rel8
        _opcodeTable[0xEB] = () =>
        {
            sbyte rel = (sbyte)Decoder.FetchByte();
            Registers.IP = (ushort)(Registers.IP + rel);
        };

        // 0xCD: INT imm8
        _opcodeTable[0xCD] = () =>
        {
            byte vector = Decoder.FetchByte();
            TriggerInterrupt(vector);
        };

        // 0xCF: IRET
        _opcodeTable[0xCF] = () =>
        {
            Registers.IP = Pop();
            Registers.CS = Pop();
            Registers.UshortToFlags(Pop());
        };

        // 0xF4: HLT
        _opcodeTable[0xF4] = () => { IsHalted = true; };

        // 0xB0 to 0xB7: MOV reg8, imm8
        // (0xB0=AL, 0xB1=CL, 0xB2=DL, 0xB3=BL, 0xB4=AH, 0xB5=CH, 0xB6=DH, 0xB7=BH)
        for (int i = 0; i < 8; i++)
        {
            int regIndex = i;
            _opcodeTable[0xB0 + i] = () =>
            {
                byte imm = Decoder.FetchByte();
                Registers.SetRegister8(regIndex, imm);
            };
        }
    }

    private ushort ExecuteAdd16(ushort a, ushort b)
    {
        uint result = (uint)a + b;
        ushort res16 = (ushort)result;

        UpdateZeroSignParityFlags(res16);
        Registers.SetFlag(CpuFlags.Carry, result > 0xFFFF);
        Registers.SetFlag(CpuFlags.Overflow, (((a ^ b ^ 0x8000) & (res16 ^ a)) & 0x8000) != 0);

        return res16;
    }

    private void UpdateZeroSignParityFlags(ushort val)
    {
        Registers.SetFlag(CpuFlags.Zero, val == 0);
        Registers.SetFlag(CpuFlags.Sign, (val & 0x8000) != 0);

        // Parity is calculated on low byte only
        byte low = (byte)(val & 0xFF);
        int bitsSet = Helpers.PopCount(low);
        Registers.SetFlag(CpuFlags.Parity, (bitsSet % 2) == 0);
    }

    private void UpdateTestFlags8(byte result)
    {
        Registers.SetFlag(CpuFlags.Carry, false);
        Registers.SetFlag(CpuFlags.Overflow, false);
        Registers.SetFlag(CpuFlags.Zero, result == 0);
        Registers.SetFlag(CpuFlags.Sign, (result & 0x80) != 0);
        Registers.SetFlag(CpuFlags.Parity, CalculateParity(result));
    }

    private void UpdateTestFlags16(ushort result)
    {
        Registers.SetFlag(CpuFlags.Carry, false);
        Registers.SetFlag(CpuFlags.Overflow, false);
        Registers.SetFlag(CpuFlags.Zero, result == 0);
        Registers.SetFlag(CpuFlags.Sign, (result & 0x8000) != 0);
        Registers.SetFlag(CpuFlags.Parity, CalculateParity((byte)(result & 0xFF)));
    }

    private static bool CalculateParity(byte value)
    {
        int count = 0;
        for (int i = 0; i < 8; i++)
        {
            if ((value & (1 << i)) != 0) count++;
        }
        return (count % 2) == 0; // True if even number of 1-bits
    }


}


public static class Helpers
{
    public static int PopCount(uint x)
    {
        x -= ((x >> 1) & 0x55555555u);
        x = (x & 0x33333333u) + ((x >> 2) & 0x33333333u);
        return (int)((((x + (x >> 4)) & 0x0F0F0F0Fu) * 0x01010101u) >> 24);
    }
}
