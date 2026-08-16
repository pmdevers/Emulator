namespace Emulator.System._8088;

public class Bus : IBus
{
    private const int MemorySize = 1024 * 1024; // 1 MB Address Space
    private readonly byte[] _ram = new byte[MemorySize];

    // Extensible hooks for I/O ports
    private readonly Dictionary<ushort, Func<byte>> _ioReadHooks = new();
    private readonly Dictionary<ushort, Action<byte>> _ioWriteHooks = new();

    public bool TraceIoReads { get; set; }
    public bool TraceIoWrites { get; set; }
    public HashSet<ushort> TracedIoPorts { get; } = [];
    public Action<string>? IoTraceSink { get; set; } = global::System.Console.WriteLine;

    public bool TraceIvt08Writes { get; set; }
    public Action<string>? MemTraceSink { get; set; } = global::System.Console.WriteLine;

    private bool ShouldTraceIoPort(ushort port) => TracedIoPorts.Count == 0 || TracedIoPorts.Contains(port);

    private void TraceIo(string line)
    {
        IoTraceSink?.Invoke(line);
    }

    public byte ReadByte(uint physicalAddress)
    {
        physicalAddress &= 0xFFFFF; // 20-bit address bus wrap
        return _ram[physicalAddress];
    }

    public void WriteByte(uint physicalAddress, byte value)
    {
        physicalAddress &= 0xFFFFF;
        _ram[physicalAddress] = value;

        if (TraceIvt08Writes && physicalAddress >= 0x20 && physicalAddress <= 0x23)
            MemTraceSink?.Invoke($"MEM[{physicalAddress:X5}h] <= {value:X2}h");
    }

    public ushort ReadWord(uint physicalAddress)
    {
        byte low = ReadByte(physicalAddress);
        byte high = ReadByte(physicalAddress + 1);
        return (ushort)(low | (high << 8));
    }

    public void WriteWord(uint physicalAddress, ushort value)
    {
        WriteByte(physicalAddress, (byte)(value & 0xFF));
        WriteByte(physicalAddress + 1, (byte)(value >> 8));
    }

    public byte InPort(ushort port)
    {
        bool handled = _ioReadHooks.TryGetValue(port, out var hook);
        byte value = handled ? hook!() : (byte)0xFF;

        if (TraceIoReads && ShouldTraceIoPort(port))
            TraceIo($"IN  {port:X4}h => {value:X2}h{(handled ? "" : " (unhandled)")}");

        return value;
    }

    public void OutPort(ushort port, byte value)
    {
        bool handled = _ioWriteHooks.TryGetValue(port, out var hook);

        if (TraceIoWrites && ShouldTraceIoPort(port))
            TraceIo($"OUT {port:X4}h <= {value:X2}h{(handled ? "" : " (unhandled)")}");

        if (handled)
            hook!(value);
    }

    public void RegisterIoRead(ushort port, Func<byte> hook) => _ioReadHooks[port] = hook;
    public void RegisterIoWrite(ushort port, Action<byte> hook) => _ioWriteHooks[port] = hook;

    public Span<byte> GetMemorySlice(uint address, int length) =>
        _ram.AsSpan((int)(address & 0xFFFFF), length);
}
