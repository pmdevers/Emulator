using Silk.NET.SDL;

namespace Emulator.System._8088;

public class Keyboard8042
{
    public Keyboard8042(CPU cpu)
    {
        cpu.Bus.RegisterIoRead(0x60, ReadPort60);
        cpu.Bus.RegisterIoWrite(0x60, WritePort60);
        cpu.Bus.RegisterIoRead(0x61, ReadPort61);
        cpu.Bus.RegisterIoWrite(0x61, WritePort61);
        cpu.Bus.RegisterIoRead(0x64, ReadPort64);
        cpu.Bus.RegisterIoWrite(0x64, WritePort64);
        _cpu = cpu;
    }

    private readonly Queue<byte> _outputBuffer = new();
    private readonly CPU _cpu;

    /// <summary>
    /// Inject a key press from an SDL scancode (called from the SDL event loop).
    /// </summary>
    public void InjectSdlScancode(Scancode scancode)
    {
        byte makeCode = GetXtScanCodeFromSdl(scancode);
        if (makeCode == 0) return;
        SendScanCode(makeCode);
        SendScanCode((byte)(makeCode | 0x80));
    }
    private byte _commandByte = 0x47; // Default: IRQ1 enabled, translation enabled
    private byte _port61Value = 0x00;

    // Status Register (Port 0x64 Read) Bits:
    // Bit 0: Output Buffer Full
    // Bit 1: Input Buffer Full
    // Bit 2: System Flag (1 = Passed POST)
    // Bit 3: Command/Data (0 = Data, 1 = Command)
    // Bit 4: Keyboard Lock (1 = Unlocked)
    private const byte STATUS_OUTPUT_FULL = 0x01;
    private const byte STATUS_INPUT_FULL = 0x02;
    private const byte STATUS_SYS_FLAG = 0x04;
    private const byte STATUS_UNLOCKED = 0x10;

    #region I/O Port Handlers

    /// <summary>
    /// Port 0x60 (Read): Returns the oldest byte from the 8042 Output Buffer.
    /// Reading clears IRQ 1 line and pops the buffer.
    /// </summary>
    public byte ReadPort60()
    {
        if (_outputBuffer.Count == 0)
            return 0x00;

        byte data = _outputBuffer.Dequeue();

        // If more bytes remain, queue another IRQ 1 for the next instruction boundary
        if (_outputBuffer.Count > 0 && (_commandByte & 0x01) != 0)
        {
            _cpu.RequestInterrupt(0x09);
        }

        return data;
    }

    /// <summary>
    /// Port 0x60 (Write): Send data parameter to 8042 controller or keyboard device.
    /// </summary>
    public void WritePort60(byte data)
    {
        // Respond with ACK (0xFA) for standard keyboard commands
        EnqueueResponse(0xFA);
    }

    /// <summary>
    /// Port 0x61 (Read/Write): System Control Port / PPI Port B (PC/XT Compatibility).
    /// Bit 7 toggle historically cleared the XT keyboard latch.
    /// </summary>
    public byte ReadPort61() => _port61Value;

    public void WritePort61(byte data)
    {
        _port61Value = data;
        // Bit 7 transition resets IRQ latch on XT systems
        if ((data & 0x80) != 0 && _outputBuffer.Count > 0)
        {
            _outputBuffer.Clear();
        }
    }

    /// <summary>
    /// Port 0x64 (Read): Returns 8042 Controller Status Register.
    /// </summary>
    public byte ReadPort64()
    {
        byte status = STATUS_SYS_FLAG | STATUS_UNLOCKED;

        if (_outputBuffer.Count > 0)
            status |= STATUS_OUTPUT_FULL;

        return status;
    }

    /// <summary>
    /// Port 0x64 (Write): Send Command to 8042 Controller.
    /// </summary>
    public void WritePort64(byte command)
    {
        switch (command)
        {
            case 0x20: // Read Command Byte
                EnqueueResponse(_commandByte);
                break;

            case 0x60: // Write Command Byte (Next byte sent to 0x60 is stored)
                // Handled in simplified mode
                break;

            case 0xAA: // Self Test
                EnqueueResponse(0x55); // 0x55 = Test Passed
                break;

            case 0xAB: // Interface Test
                EnqueueResponse(0x00); // 0x00 = No errors
                break;

            case 0xAD: // Disable Keyboard
                _commandByte |= 0x10;
                break;

            case 0xAE: // Enable Keyboard
                _commandByte &= 0xEF;
                break;

            default:
                EnqueueResponse(0xFA); // ACK
                break;
        }
    }

    #endregion

    #region Key Event Injection & IRQ Signaling

    /// <summary>
    /// Enqueues raw scan codes into output buffer and fires IRQ 1 (INT 09h).
    /// </summary>
    public void SendScanCode(byte scanCode)
    {
        _outputBuffer.Enqueue(scanCode);

        // Queue IRQ 1 for safe delivery between CPU instructions
        if ((_commandByte & 0x01) != 0)
        {
            _cpu.RequestInterrupt(0x09);
        }
    }

    /// <summary>
    /// Helper to convert C# Console keys to IBM XT Scan Codes (Set 1 Make/Break codes).
    /// </summary>
    public void InjectKeyPress(ConsoleKey key)
    {
        byte makeCode = GetXtScanCode(key);
        if (makeCode == 0) return;

        // Make code (Key Down)
        SendScanCode(makeCode);

        // Break code (Key Up = Make Code | 0x80)
        byte breakCode = (byte)(makeCode | 0x80);
        SendScanCode(breakCode);
    }

    private void EnqueueResponse(byte b)
    {
        _outputBuffer.Enqueue(b);
        if ((_commandByte & 0x01) != 0)
        {
            _cpu.RequestInterrupt(0x09);
        }
    }

    private static byte GetXtScanCode(ConsoleKey key) => key switch
    {
        ConsoleKey.Escape    => 0x01,
        ConsoleKey.D1        => 0x02,
        ConsoleKey.D2        => 0x03,
        ConsoleKey.D3        => 0x04,
        ConsoleKey.D4        => 0x05,
        ConsoleKey.D5        => 0x06,
        ConsoleKey.D6        => 0x07,
        ConsoleKey.D7        => 0x08,
        ConsoleKey.D8        => 0x09,
        ConsoleKey.D9        => 0x0A,
        ConsoleKey.D0        => 0x0B,
        ConsoleKey.Backspace => 0x0E,
        ConsoleKey.Tab       => 0x0F,
        ConsoleKey.Q         => 0x10,
        ConsoleKey.W         => 0x11,
        ConsoleKey.E         => 0x12,
        ConsoleKey.R         => 0x13,
        ConsoleKey.T         => 0x14,
        ConsoleKey.Y         => 0x15,
        ConsoleKey.U         => 0x16,
        ConsoleKey.I         => 0x17,
        ConsoleKey.O         => 0x18,
        ConsoleKey.P         => 0x19,
        ConsoleKey.Enter     => 0x1C,
        ConsoleKey.A         => 0x1E,
        ConsoleKey.S         => 0x1F,
        ConsoleKey.D         => 0x20,
        ConsoleKey.F         => 0x21,
        ConsoleKey.G         => 0x22,
        ConsoleKey.H         => 0x23,
        ConsoleKey.J         => 0x24,
        ConsoleKey.K         => 0x25,
        ConsoleKey.L         => 0x26,
        ConsoleKey.Z         => 0x2C,
        ConsoleKey.X         => 0x2D,
        ConsoleKey.C         => 0x2E,
        ConsoleKey.V         => 0x2F,
        ConsoleKey.B         => 0x30,
        ConsoleKey.N         => 0x31,
        ConsoleKey.M         => 0x32,
        ConsoleKey.Spacebar  => 0x39,
        _ => 0x00
    };

    private static byte GetXtScanCodeFromSdl(Scancode sc) => sc switch
    {
        Scancode.ScancodeEscape    => 0x01,
        Scancode.Scancode1         => 0x02,
        Scancode.Scancode2         => 0x03,
        Scancode.Scancode3         => 0x04,
        Scancode.Scancode4         => 0x05,
        Scancode.Scancode5         => 0x06,
        Scancode.Scancode6         => 0x07,
        Scancode.Scancode7         => 0x08,
        Scancode.Scancode8         => 0x09,
        Scancode.Scancode9         => 0x0A,
        Scancode.Scancode0         => 0x0B,
        Scancode.ScancodeBackspace => 0x0E,
        Scancode.ScancodeTab       => 0x0F,
        Scancode.ScancodeQ         => 0x10,
        Scancode.ScancodeW         => 0x11,
        Scancode.ScancodeE         => 0x12,
        Scancode.ScancodeR         => 0x13,
        Scancode.ScancodeT         => 0x14,
        Scancode.ScancodeY         => 0x15,
        Scancode.ScancodeU         => 0x16,
        Scancode.ScancodeI         => 0x17,
        Scancode.ScancodeO         => 0x18,
        Scancode.ScancodeP         => 0x19,
        Scancode.ScancodeReturn    => 0x1C,
        Scancode.ScancodeA         => 0x1E,
        Scancode.ScancodeS         => 0x1F,
        Scancode.ScancodeD         => 0x20,
        Scancode.ScancodeF         => 0x21,
        Scancode.ScancodeG         => 0x22,
        Scancode.ScancodeH         => 0x23,
        Scancode.ScancodeJ         => 0x24,
        Scancode.ScancodeK         => 0x25,
        Scancode.ScancodeL         => 0x26,
        Scancode.ScancodeZ         => 0x2C,
        Scancode.ScancodeX         => 0x2D,
        Scancode.ScancodeC         => 0x2E,
        Scancode.ScancodeV         => 0x2F,
        Scancode.ScancodeB         => 0x30,
        Scancode.ScancodeN         => 0x31,
        Scancode.ScancodeM         => 0x32,
        Scancode.ScancodeSpace     => 0x39,
        _ => 0x00
    };

    #endregion
}
