namespace Emulator.System._8088;

public class InstructionDecoder(Registers registers, IBus bus)
{
    private readonly Registers _registers = registers;
    private readonly IBus _bus = bus;

    public static uint CalculatePhysicalAddress(ushort segment, ushort offset) =>
        ((uint)segment << 4) + offset;

    public ushort ResolveEffectiveAddress(ModRM modrm, ushort? segmentOverride, out ushort defaultSegment)
    {
        short displacement = 0;

        // Fetch displacement if needed
        if (modrm.Mod == 1)
        {
            displacement = (sbyte)FetchByte();
        }
        else if (modrm.Mod == 2 || (modrm.Mod == 0 && modrm.RM == 6))
        {
            displacement = (short)FetchWord();
        }

        // Mod = 3 is direct register operand (not a memory address)
        if (modrm.Mod == 3)
        {
            defaultSegment = _registers.DS;
            return 0;
        }

        ushort baseOffset = modrm.RM switch
        {
            0 => (ushort)(_registers.BX + _registers.SI),
            1 => (ushort)(_registers.BX + _registers.DI),
            2 => (ushort)(_registers.BP + _registers.SI),
            3 => (ushort)(_registers.BP + _registers.DI),
            4 => _registers.SI,
            5 => _registers.DI,
            6 => modrm.Mod == 0 ? (ushort)0 : _registers.BP, // Direct address when Mod == 0
            7 => _registers.BX,
            _ => 0
        };

        // BP-based addressing uses SS by default
        bool usesBp = (modrm.RM == 2 || modrm.RM == 3 || (modrm.RM == 6 && modrm.Mod != 0));
        defaultSegment = segmentOverride ?? (usesBp ? _registers.SS : _registers.DS);

        return (ushort)(baseOffset + displacement);
    }

    public byte FetchByte()
    {
        uint addr = CalculatePhysicalAddress(_registers.CS, _registers.IP);
        byte b = _bus.ReadByte(addr);
        _registers.IP++;
        return b;
    }

    public ushort FetchWord()
    {
        byte low = FetchByte();
        byte high = FetchByte();
        return (ushort)(low | (high << 8));
    }
}

public struct Operand8
{
    public byte Value { get; set; }
    public Action<byte> WriteBack { get; set; }
}

public struct Operand16
{
    public ushort Value { get; set; }
    public Action<ushort> WriteBack { get; set; }
}

public static class DecoderExtensions
{
    public static Operand8 GetRM8(this InstructionDecoder decoder, ModRM modrm, Registers regs, IBus bus, ushort? segOverride)
    {
        if (modrm.Mod == 3)
        {
            return new Operand8
            {
                Value = regs.GetRegister8(modrm.RM),
                WriteBack = val => regs.SetRegister8(modrm.RM, val)
            };
        }

        ushort offset = decoder.ResolveEffectiveAddress(modrm, segOverride, out ushort defaultSeg);
        uint physAddr = InstructionDecoder.CalculatePhysicalAddress(defaultSeg, offset);

        return new Operand8
        {
            Value = bus.ReadByte(physAddr),
            WriteBack = val => bus.WriteByte(physAddr, val)
        };
    }

    public static Operand16 GetRM16(this InstructionDecoder decoder, ModRM modrm, Registers regs, IBus bus, ushort? segOverride)
    {
        if (modrm.Mod == 3)
        {
            return new Operand16
            {
                Value = regs.GetRegister16(modrm.RM),
                WriteBack = val => regs.SetRegister16(modrm.RM, val)
            };
        }

        ushort offset = decoder.ResolveEffectiveAddress(modrm, segOverride, out ushort defaultSeg);
        uint physAddr = InstructionDecoder.CalculatePhysicalAddress(defaultSeg, offset);

        return new Operand16
        {
            Value = bus.ReadWord(physAddr),
            WriteBack = val => bus.WriteWord(physAddr, val)
        };
    }
}
