namespace Emulator.System._8088;

public static class ProgramLoader
{
    public static void LoadComProgram(CPU cpu, byte[] programData, ushort loadSegment = 0x1000)
    {
        // Setup Segment Registers for .COM executable model
        cpu.Registers.CS = loadSegment;
        cpu.Registers.DS = loadSegment;
        cpu.Registers.ES = loadSegment;
        cpu.Registers.SS = loadSegment;

        // .COM files load at offset 0x0100
        cpu.Registers.IP = 0x0100;
        cpu.Registers.SP = 0xFFFE; // Top of segment

        uint startAddr = InstructionDecoder.CalculatePhysicalAddress(loadSegment, 0x0100);
        for (int i = 0; i < programData.Length; i++)
        {
            cpu.Bus.WriteByte((uint)(startAddr + i), programData[i]);
        }
    }
}
