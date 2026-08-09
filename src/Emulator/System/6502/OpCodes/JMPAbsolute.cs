namespace Emulator.System;

public record JMPAbsolute(byte Opcode, string Description, ushort Size) : OpCode(Opcode, Description, Size)
{
    public override int Execute(ICPU cpu)
    {
        byte low = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 1));
        byte high = cpu.Systembus.ReadByte((ushort)(cpu.Registers.PC + 2));
        ushort address = Registers.GetValue16(high, low);

        cpu.Registers.PC = new ProgramCounter(address);
        return 3;
    }
}
