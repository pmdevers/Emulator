namespace Emulator.System._8088;

[Flags]
public enum CpuFlags : ushort
{
    None = 0,
    Carry = 1 << 0,  // CF
    Reserved1 = 1 << 1,  // Always 1 in real 8086/8088
    Parity = 1 << 2,  // PF
    Reserved3 = 1 << 3,  // Always 0
    Auxiliary = 1 << 4,  // AF
    Reserved5 = 1 << 5,  // Always 0
    Zero = 1 << 6,  // ZF
    Sign = 1 << 7,  // SF
    Trap = 1 << 8,  // TF
    Interrupt = 1 << 9,  // IF
    Direction = 1 << 10, // DF
    Overflow = 1 << 11  // OF
}
