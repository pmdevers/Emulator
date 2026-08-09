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

    /// <summary>
    /// Loads a .COM file from disk and executes it like <see cref="LoadComProgram"/>.
    /// </summary>
    public static void LoadComFile(CPU cpu, string path, ushort loadSegment = 0x1000)
    {
        byte[] data = File.ReadAllBytes(path);
        LoadComProgram(cpu, data, loadSegment);
    }

    /// <summary>
    /// Loads a raw ROM image from disk into physical memory, top-aligned so that
    /// the image ends at 0xFFFFF (the top of the 8088's 1 MB address space).
    /// This ensures the 8088 reset vector at physical 0xFFFF0 (0xFFFF:0x0000)
    /// falls inside the ROM image, as it does on real hardware.
    /// CS:IP is set to 0xFFFF:0x0000 to match the hardware reset vector.
    /// </summary>
    /// <param name="cpu">Target CPU.</param>
    /// <param name="path">Path to the ROM file.</param>
    public static void LoadRomFile(CPU cpu, string path)
    {
        byte[] data = File.ReadAllBytes(path);

        // Top-align: place the ROM so its last byte is at physical 0xFFFFF.
        // e.g. 64 KB ROM → 0xF0000, 8 KB ROM → 0xFE000
        uint physicalAddress = (uint)(0x100000 - data.Length);

        for (int i = 0; i < data.Length; i++)
            cpu.Bus.WriteByte(physicalAddress + (uint)i, data[i]);

        // 8088 hardware reset vector: CS=0xFFFF, IP=0x0000 → physical 0xFFFF0
        cpu.Registers.CS = 0xFFFF;
        cpu.Registers.IP = 0x0000;
    }
}
