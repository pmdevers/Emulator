namespace Emulator.System;

public record LDAAbsolute(byte Opcode, string Description, ushort Size) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cpu)
    {
        byte low = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 1));
        byte high = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 2));
        ushort address = Registers.GetValue16(high, low);

        byte value = cpu.Systembus.ReadByte(address);
        cpu.Registers.SetValue("A", value);
        return 4;
    }
}
