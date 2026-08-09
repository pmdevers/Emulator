namespace Emulator.System;

public record STAZeroPage(byte Opcode, string Description, ushort Size) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cpu)
    {
        byte zeroPageAddress = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 1));
        byte value = cpu.Registers.GetValue("A");
        cpu.Systembus.WriteByte(zeroPageAddress, value);
        return 3;
    }
}
