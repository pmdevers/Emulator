namespace Emulator.System;

public class InstructionSet()
{
    private static readonly Dictionary<byte, OpCode> Instructions = InstructionSetBuilder.Build();

    public OpCode GetOpCode(byte opcode)
    {
        if (Instructions.TryGetValue(opcode, out var opCode))
        {
            return opCode;
        }

        throw new NotImplementedException($"Opcode {opcode:X2} not implemented.");
    }
}
