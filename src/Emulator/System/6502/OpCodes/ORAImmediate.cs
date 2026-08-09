namespace Emulator.System;

public record ORAImmediate(byte Opcode, string Description, ushort Size) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cpu)
    {
        byte immediate = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 1));
        byte a = cpu.Registers.GetValue("A");
        cpu.Registers.SetValue("A", (byte)(a | immediate));
        return 2;
    }
}
