using Emulator.System._8088;

namespace Emulator.System;

public class CPU_6502A(IBus systembus) : ICPU
{
    private readonly InstructionSet _instructionSet = new();

    private const byte FlagCarry = 0x01;
    private const byte FlagZero = 0x02;
    private const byte FlagInterruptDisable = 0x04;
    private const byte FlagDecimal = 0x08;
    private const byte FlagBreak = 0x10;
    private const byte FlagUnused = 0x20;
    private const byte FlagOverflow = 0x40;
    private const byte FlagNegative = 0x80;

    public Registers Registers { get; } = new(["A", "X", "Y", "P"]);
    public IBus Systembus => systembus;

    public bool Halted { get; private set; }
    public byte LastIllegalOpcode { get; private set; }
    public ushort LastIllegalAddress { get; private set; }

    private ProgramCounter _lastPc;

    // Ring buffer of last 8 unique PCs for tracing
    private readonly ushort[] _pcTrace = new ushort[8];
    private int _pcTraceIndex;
    public ReadOnlySpan<ushort> PcTrace => _pcTrace;
    public int PcTraceIndex => _pcTraceIndex;

    public void Reset()
    {
        Registers.Reset();
        Registers.PC.Set(ReadWord(0xFFFC));
        Halted = false;
        LastIllegalOpcode = 0;
        LastIllegalAddress = 0;
        Array.Clear(_pcTrace);
        _pcTraceIndex = 0;
    }

    public int Next()
    {
        if (Halted)
        {
            return 1;
        }

        ushort startPc = Registers.PC;
        byte raw = Systembus.ReadByte(startPc);
        OpCode opCode = _instructionSet.GetOpCode(raw);

        int cycles = opCode.Execute(this);

        if ((ushort)Registers.PC == startPc)
        {
            Registers.PC.Increment(opCode);
        }

        _lastPc = new(Registers.PC);

        // Record in ring buffer
        _pcTrace[_pcTraceIndex] = startPc;
        _pcTraceIndex = (_pcTraceIndex + 1) % _pcTrace.Length;

        return cycles;
    }

    public void Kill()
    {
        LastIllegalOpcode = Systembus.ReadByte(Registers.PC);
        LastIllegalAddress = Registers.PC;
        Halted = true;
    }

    public byte ReadByte(ushort address) => Systembus.ReadByte(address);

    public void WriteByte(ushort address, byte value) => Systembus.WriteByte(address, value);

    public ushort ReadWord(ushort address)
    {
        byte low = ReadByte(address);
        byte high = ReadByte((ushort)(address + 1));
        return Registers.GetValue16(high, low);
    }

    public ushort ReadWordZeroPage(byte address)
    {
        byte low = ReadByte(address);
        byte high = ReadByte((byte)(address + 1));
        return Registers.GetValue16(high, low);
    }

    public void PushByte(byte value)
    {
        WriteByte(Registers.SP, value);
        Registers.SP = (ushort)(0x0100 | ((Registers.SP - 1) & 0x00FF));
    }

    public byte PullByte()
    {
        Registers.SP = (ushort)(0x0100 | ((Registers.SP + 1) & 0x00FF));
        return ReadByte(Registers.SP);
    }

    public void PushWord(ushort value)
    {
        PushByte(Registers.GetHighByte(value));
        PushByte(Registers.GetLowByte(value));
    }

    public ushort PullWord()
    {
        byte low = PullByte();
        byte high = PullByte();
        return Registers.GetValue16(high, low);
    }

    public bool GetFlag(byte flag) => (Registers.P & flag) != 0;

    public void SetFlag(byte flag, bool value)
    {
        Registers.P = value ? (byte)(Registers.P | flag) : (byte)(Registers.P & ~flag);
        Registers.P |= FlagUnused;
    }

    public void SetZeroAndNegative(byte value)
    {
        SetFlag(FlagZero, value == 0);
        SetFlag(FlagNegative, (value & 0x80) != 0);
    }

    public void BranchRelative(bool condition)
    {
        if (!condition)
        {
            return;
        }

        sbyte offset = unchecked((sbyte)ReadByte((ushort)(Registers.PC + 1)));
        Registers.PC.Set((ushort)(Registers.PC + 2 + offset));
    }

    public ushort GetImmediateAddress() => (ushort)(Registers.PC + 1);

    public ushort GetZeroPageAddress() => ReadByte((ushort)(Registers.PC + 1));

    public ushort GetZeroPageXAddress() => (byte)(ReadByte((ushort)(Registers.PC + 1)) + Registers.X);

    public ushort GetZeroPageYAddress() => (byte)(ReadByte((ushort)(Registers.PC + 1)) + Registers.Y);

    public ushort GetAbsoluteAddress()
    {
        byte low = ReadByte((ushort)(Registers.PC + 1));
        byte high = ReadByte((ushort)(Registers.PC + 2));
        return Registers.GetValue16(high, low);
    }

    public ushort GetAbsoluteXAddress() => (ushort)(GetAbsoluteAddress() + Registers.X);

    public ushort GetAbsoluteYAddress() => (ushort)(GetAbsoluteAddress() + Registers.Y);

    public ushort GetIndirectAddress()
    {
        ushort pointer = GetAbsoluteAddress();
        byte low = ReadByte(pointer);
        ushort next = (ushort)((pointer & 0xFF00) | ((pointer + 1) & 0x00FF));
        byte high = ReadByte(next);
        return Registers.GetValue16(high, low);
    }

    public ushort GetIndexedIndirectXAddress()
    {
        byte pointer = (byte)(ReadByte((ushort)(Registers.PC + 1)) + Registers.X);
        return ReadWordZeroPage(pointer);
    }

    public ushort GetIndirectIndexedYAddress()
    {
        byte pointer = ReadByte((ushort)(Registers.PC + 1));
        return (ushort)(ReadWordZeroPage(pointer) + Registers.Y);
    }

    public void DoInterrupt(ushort vector, bool setBreakFlag)
    {
        PushWord(Registers.PC);
        byte status = Registers.P;
        status = setBreakFlag ? (byte)(status | FlagBreak) : (byte)(status & ~FlagBreak);
        status |= FlagUnused;
        PushByte(status);
        SetFlag(FlagInterruptDisable, true);
        Registers.PC.Set(ReadWord(vector));
    }

    public void BRK()
    {
        // BRK pushes PC+2 so RTI returns past the BRK operand byte
        Registers.PC.Set((ushort)(Registers.PC + 2));
        DoInterrupt(0xFFFE, true);
    }

    public void IRQ()
    {
        if (!GetFlag(FlagInterruptDisable))
        {
            DoInterrupt(0xFFFE, false);
        }
    }

    public void NMI() => DoInterrupt(0xFFFA, false);

    public void ReturnFromInterrupt()
    {
        Registers.P = (byte)((PullByte() & ~FlagBreak) | FlagUnused);
        Registers.PC.Set(PullWord());
    }

    public static byte C => FlagCarry;
    public static byte Z => FlagZero;
    public static byte I => FlagInterruptDisable;
    public static byte D => FlagDecimal;
    public static byte B => FlagBreak;
    public static byte V => FlagOverflow;
    public static byte N => FlagNegative;
}
