namespace Emulator.System._8088;

public class Registers
{
    // General Purpose Registers
    public ushort AX { get; set; }
    public ushort BX { get; set; }
    public ushort CX { get; set; }
    public ushort DX { get; set; }

    // 8-bit register views
    public byte AL { get => (byte)(AX & 0xFF); set => AX = (ushort)((AX & 0xFF00) | value); }
    public byte AH { get => (byte)(AX >> 8); set => AX = (ushort)((AX & 0x00FF) | (value << 8)); }
    public byte BL { get => (byte)(BX & 0xFF); set => BX = (ushort)((BX & 0xFF00) | value); }
    public byte BH { get => (byte)(BX >> 8); set => BX = (ushort)((BX & 0x00FF) | (value << 8)); }
    public byte CL { get => (byte)(CX & 0xFF); set => CX = (ushort)((CX & 0xFF00) | value); }
    public byte CH { get => (byte)(CX >> 8); set => CX = (ushort)((CX & 0x00FF) | (value << 8)); }
    public byte DL { get => (byte)(DX & 0xFF); set => DX = (ushort)((DX & 0xFF00) | value); }
    public byte DH { get => (byte)(DX >> 8); set => DX = (ushort)((DX & 0x00FF) | (value << 8)); }

    // Index & Pointer Registers
    public ushort SP { get; set; }
    public ushort BP { get; set; }
    public ushort SI { get; set; }
    public ushort DI { get; set; }

    // Segment Registers
    public ushort CS { get; set; }
    public ushort DS { get; set; }
    public ushort SS { get; set; }
    public ushort ES { get; set; }

    // Instruction Pointer & Flags
    public ushort IP { get; set; }
    public CpuFlags Flags { get; set; } = CpuFlags.Reserved1;

    public ushort GetRegister16(int index) => index switch
    {
        0 => AX,
        1 => CX,
        2 => DX,
        3 => BX,
        4 => SP,
        5 => BP,
        6 => SI,
        7 => DI,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    public void SetRegister16(int index, ushort value)
    {
        switch (index)
        {
            case 0: AX = value; break;
            case 1: CX = value; break;
            case 2: DX = value; break;
            case 3: BX = value; break;
            case 4: SP = value; break;
            case 5: BP = value; break;
            case 6: SI = value; break;
            case 7: DI = value; break;
        }
    }

    public byte GetRegister8(int index) => index switch
    {
        0 => AL,
        1 => CL,
        2 => DL,
        3 => BL,
        4 => AH,
        5 => CH,
        6 => DH,
        7 => BH,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    public void SetRegister8(int index, byte value)
    {
        switch (index)
        {
            case 0: AL = value; break;
            case 1: CL = value; break;
            case 2: DL = value; break;
            case 3: BL = value; break;
            case 4: AH = value; break;
            case 5: CH = value; break;
            case 6: DH = value; break;
            case 7: BH = value; break;
        }
    }

    public ushort GetSegment(int index) => index switch
    {
        0 => ES,
        1 => CS,
        2 => SS,
        3 => DS,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    public void SetSegment(int index, ushort value)
    {
        switch (index)
        {
            case 0: ES = value; break;
            case 1: CS = value; break;
            case 2: SS = value; break;
            case 3: DS = value; break;
        }
    }


}

public static class FlagExtensions
{
    public static void SetFlag(this Registers regs, CpuFlags flag, bool value)
    {
        if (value)
            regs.Flags |= flag;
        else
            regs.Flags &= ~flag;
    }

    public static bool HasFlag(this Registers regs, CpuFlags flag)
        => (regs.Flags & flag) == flag;

    public static ushort FlagsToUshort(this Registers regs)
        => (ushort)regs.Flags;

    public static void UshortToFlags(this Registers regs, ushort val)
        => regs.Flags = (CpuFlags)val;
}
