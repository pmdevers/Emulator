namespace Emulator.System;

public record LDAImmediate(byte Opcode, string Description, ushort Size) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cpu)
    {
        byte immediateValue = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 1));
        cpu.Registers.SetValue("A", immediateValue);
        return 2;
    }
}
