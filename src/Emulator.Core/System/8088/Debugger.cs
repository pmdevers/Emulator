namespace Emulator.System._8088;

public class Debugger(CPU cpu)
{
    private int _debugTop = -1;

    public HashSet<uint> Breakpoints { get; } = new();

    public void AddBreakpoint(ushort segment, ushort offset) =>
        Breakpoints.Add(InstructionDecoder.CalculatePhysicalAddress(segment, offset));

    public void Step()
    {
        uint currentPhys = InstructionDecoder.CalculatePhysicalAddress(cpu.Registers.CS, cpu.Registers.IP);
        if (Breakpoints.Contains(currentPhys))
        {
            Console.WriteLine($"[DEBUG] Hit Breakpoint at {FormatAddress(cpu.Registers.CS, cpu.Registers.IP)}");
        }

        cpu.Step();
    }

    public void DumpRegisters()
    {
        if (_debugTop == -1)
            _debugTop = Console.CursorTop;

        Console.SetCursorPosition(0, _debugTop);

        var r = cpu.Registers;
        Console.WriteLine("--------------------- REGISTERS ---------------------");
        Console.WriteLine($"AX: {r.AX:X4}  BX: {r.BX:X4}  CX: {r.CX:X4}  DX: {r.DX:X4}");
        Console.WriteLine($"SP: {r.SP:X4}  BP: {r.BP:X4}  SI: {r.SI:X4}  DI: {r.DI:X4}");
        Console.WriteLine($"CS: {r.CS:X4}  DS: {r.DS:X4}  SS: {r.SS:X4}  ES: {r.ES:X4}");
        Console.WriteLine($"IP: {r.IP:X4}  FL: {r.Flags}");
        Console.WriteLine("-----------------------------------------------------");
    }

    public static string FormatAddress(ushort seg, ushort off) => $"{seg:X4}:{off:X4}";
}
