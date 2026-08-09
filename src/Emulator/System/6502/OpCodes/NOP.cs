namespace Emulator.System;

public record NOP(byte Opcode, string Description, ushort Size) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cpu)
    {
        return 2;
    }
};
