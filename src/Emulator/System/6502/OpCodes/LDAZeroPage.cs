namespace Emulator.System;

public record LDAZeroPage(byte Opcode, string Description, ushort Size) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cpu)
    {
        byte zeroPageAddress = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 1));
        byte value = cpu.Systembus.ReadByte(zeroPageAddress);
        cpu.Registers.SetValue("A", value);
        return 3;
    }
}
