namespace Emulator.System;

public sealed record Opcode6502(
    byte Opcode,
    string Description,
    ushort Size,
    Func<CPU_6502A, int> Handler) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cPU)
    {
        if (cPU is not CPU_6502A cpu6502)
        {
            throw new InvalidOperationException("Opcode6502 can only execute on CPU_6502A.");
        }

        return Handler(cpu6502);
    }
}
