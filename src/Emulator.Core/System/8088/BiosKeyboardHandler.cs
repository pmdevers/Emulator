namespace Emulator.System._8088;

public class BiosKeyboardHandler
{
    // BDA (BIOS Data Area) Memory Offsets at Segment 0x0040
    private const ushort BDA_SEGMENT = 0x0040;
    private const ushort BDA_BUFFER_HEAD = 0x001A;
    private const ushort BDA_BUFFER_TAIL = 0x001C;
    private const ushort BDA_BUFFER_START = 0x001E;
    private const ushort BDA_BUFFER_END = 0x003E;
    private readonly Bus _bus;

    private readonly CPU _cpu;

    public BiosKeyboardHandler(CPU cpu, Bus bus)
    {
        _cpu = cpu;
        cpu.RegisterInterruptHandler(0x09, HandleInt09);

        bus.WriteWord(InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_HEAD), BDA_BUFFER_START);
        bus.WriteWord(InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_TAIL), BDA_BUFFER_START);
        _bus = bus;
    }

    /// <summary>
    /// Hardware IRQ 1 (INT 09h) High-Level Handler.
    /// Reads scan code from Port 0x60 and stores ASCII/ScanCode into BDA buffer.
    /// Returns true so the CPU does not attempt a real-mode IVT dispatch.
    /// </summary>
    private bool HandleInt09()
    {
        byte scanCode = _bus.InPort(0x60);
        HandleScanCode(scanCode);
        return true;
    }

    private void HandleScanCode(byte scanCode)
    {
        // 1. Read scan code from Hardware Port 0x60
        //byte scanCode = cpu.Bus.ReadPort8(0x60);

        // 2. Ignore Break Codes (key release where bit 7 is set)
        if ((scanCode & 0x80) != 0)
            return;

        // 3. Map scan code to basic ASCII char
        char ascii = MapScanCodeToAscii(scanCode);
        if (ascii == '\0') return;

        // 4. Push word (AH = ScanCode, AL = ASCII) into BDA ring buffer
        ushort wordToWrite = (ushort)((scanCode << 8) | (byte)ascii);

        uint headAddr = InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_HEAD);
        uint tailAddr = InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_TAIL);

        ushort tail = _bus.ReadWord(tailAddr);
        ushort nextTail = (ushort)(tail + 2);
        if (nextTail >= BDA_BUFFER_END) nextTail = BDA_BUFFER_START;

        ushort head = _bus.ReadWord(headAddr);

        // Check buffer overflow (if nextTail == head, buffer is full)
        if (nextTail != head)
        {
            _bus.WriteWord(InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, tail), wordToWrite);
            _bus.WriteWord(tailAddr, nextTail);
        }
    }

    private static char MapScanCodeToAscii(byte scanCode) => scanCode switch
    {
        0x10 => 'q',
        0x11 => 'w',
        0x12 => 'e',
        0x13 => 'r',
        0x14 => 't',
        0x15 => 'y',
        0x16 => 'u',
        0x17 => 'i',
        0x18 => 'o',
        0x19 => 'p',
        0x1E => 'a',
        0x1F => 's',
        0x20 => 'd',
        0x21 => 'f',
        0x22 => 'g',
        0x23 => 'h',
        0x24 => 'j',
        0x25 => 'k',
        0x26 => 'l',
        0x2C => 'z',
        0x2D => 'x',
        0x2E => 'c',
        0x2F => 'v',
        0x30 => 'b',
        0x31 => 'n',
        0x32 => 'm',
        0x39 => ' ',
        0x1C => '\r',
        _ => '\0'
    };
}
