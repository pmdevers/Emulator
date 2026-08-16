namespace Emulator.System._8088;

public partial class CPU
{
    private readonly Dictionary<byte, Func<bool>> _interruptHandlers = [];
    public Registers Registers { get; } = new();
    public IBus Bus { get; }
    public InstructionDecoder Decoder { get; }

    public bool IsHalted { get; set; }
    public ulong CycleCount { get; private set; }
    public ulong LastInstructionCycles { get; private set; }

    private ushort? _segmentOverride;
    private readonly Action[] _opcodeTable = new Action[256];
    private ulong _instructionCycleOverride;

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

    /// <summary>Set when the CPU thread terminates due to an unhandled exception.</summary>
    public Exception? LastError { get; private set; }

    /// <summary>
    /// Starts the CPU execution loop on a background thread.
    /// <paramref name="onTick"/> is called on every instruction (keep it very cheap).
    /// <paramref name="onStep"/> is called every <paramref name="stepInterval"/> instructions.
    /// <paramref name="shouldStop"/> is polled each step; returning true halts the loop.
    /// </summary>
    public Thread StartAsync(
        Action? onTick = null,
        Action<ulong>? onInstruction = null,
        Action? onStep = null,
        int stepInterval = 512,
        Func<bool>? shouldStop = null,
        double? targetCyclesPerSecond = null,
        ulong cyclesPerInstruction = 1)
    {
        var thread = new Thread(() =>
        {
            ulong count = 0;
            ulong throttleCycleBudget = 0;
            ulong throttleCounter = 0;
            var stopwatch = global::System.Diagnostics.Stopwatch.StartNew();

            try
            {
                while (!IsHalted && (shouldStop == null || !shouldStop()))
                {
                    ulong beforeCycles = CycleCount;
                    onTick?.Invoke();

                    Step();

                    ulong executedCycles = CycleCount - beforeCycles;
                    onInstruction?.Invoke(executedCycles);

                    if (onStep != null && (++count & (ulong)(stepInterval - 1)) == 0)
                        onStep.Invoke();

                    if (targetCyclesPerSecond.HasValue)
                    {
                        throttleCycleBudget += executedCycles == 0 ? cyclesPerInstruction : executedCycles;

                        if ((++throttleCounter & 0x3FFUL) == 0)
                        {
                            double expectedSeconds = throttleCycleBudget / targetCyclesPerSecond.Value;
                            double remainingSeconds = expectedSeconds - stopwatch.Elapsed.TotalSeconds;

                            if (remainingSeconds > 0)
                            {
                                int sleepMs = (int)(remainingSeconds * 1000) - 1;
                                if (sleepMs > 0)
                                    Thread.Sleep(sleepMs);

                                while (stopwatch.Elapsed.TotalSeconds < expectedSeconds)
                                    Thread.SpinWait(64);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LastError = ex;
                IsHalted = true;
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

        _segmentOverride = null;
        _repPrefix = null;
        bool prefixActive = true;
        int prefixCount = 0;

        while (prefixActive)
        {
            byte opcode = Decoder.FetchByte();

            switch (opcode)
            {
                case 0x26: _segmentOverride = Registers.ES; break; // ES segment override
                case 0x2E: _segmentOverride = Registers.CS; break; // CS segment override
                case 0x36: _segmentOverride = Registers.SS; break; // SS segment override
                case 0x3E: _segmentOverride = Registers.DS; break; // DS segment override 
                case 0x64: break; // FS segment override (386+, no-op on 8088)
                case 0x65: break; // GS segment override (386+, no-op on 8088)
                case 0xF2: _repPrefix = 0xF2; break; // REPNE / REPNZ prefix
                case 0xF3: _repPrefix = 0xF3; break; // REP / REPE / REPZ prefix
                default:
                    prefixActive = false;
                    ExecuteOpcode(opcode);
                    break;
            }

            if (prefixActive && ++prefixCount > 15)
            {
                break;
            }
        }
    }

    public void Reset()
    {
        // Real-mode reset vector
        Registers.CS = 0xFFFF;
        Registers.IP = 0x0000;

        // Initialize visible state to deterministic power-on defaults
        Registers.AX = 0;
        Registers.BX = 0;
        Registers.CX = 0;
        Registers.DX = 0;
        Registers.SI = 0;
        Registers.DI = 0;
        Registers.BP = 0;
        Registers.SP = 0;
        Registers.DS = 0;
        Registers.ES = 0;
        Registers.SS = 0;
        Registers.Flags = CpuFlags.Reserved1;

        _segmentOverride = null;
        _repPrefix = null;

        lock (_interruptLock)
            _pendingInterrupts.Clear();

        CycleCount = 0;
        LastError = null;
        IsHalted = false;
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

        _instructionCycleOverride = 0;
        handler.Invoke();

        ulong cycles = _instructionCycleOverride != 0
            ? _instructionCycleOverride
            : GetDefaultOpcodeCycles((byte)opcode);

        LastInstructionCycles = cycles;
        CycleCount += cycles;
    }

    private void SetInstructionCycles(ulong cycles)
    {
        _instructionCycleOverride = cycles;
    }

    private static ulong GetDefaultOpcodeCycles(byte opcode) => opcode switch
    {
        // 8088 timing-critical flow/control opcodes used heavily during POST
        >= 0x70 and <= 0x7F => 4, // Jcc not-taken base; taken branches override dynamically
        0xE0 => 5, // LOOPNZ base; taken overrides
        0xE1 => 5, // LOOPZ base; taken overrides
        0xE2 => 5, // LOOP base; taken overrides
        0xE3 => 6, // JCXZ base; taken overrides
        0xEB => 15, // JMP short
        0xE9 => 15, // JMP near
        0xE8 => 19, // CALL near
        0xC3 => 16, // RET near

        // Immediate I/O often used by BIOS tests
        0xE4 or 0xE5 or 0xE6 or 0xE7 => 10,
        0xEC or 0xED or 0xEE or 0xEF => 8,

        // Conservative baseline fallback until full per-opcode cycle table is added
        _ => 4
    };


    private void InitializeOpcodeTable()
    {
        // 0x90: NOP  (XCHG AX, AX — no-op)
        _opcodeTable[0x90] = () => { };

        // 0x91-0x97: XCHG AX, reg16
        for (int i = 1; i < 8; i++)
        {
            int reg = i;
            _opcodeTable[0x90 + i] = () =>
            {
                ushort tmp = Registers.AX;
                Registers.AX = Registers.GetRegister16(reg);
                Registers.SetRegister16(reg, tmp);
            };
        }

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
