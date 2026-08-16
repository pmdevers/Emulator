namespace Emulator.System._8088;

/// <summary>
/// 8042 Keyboard Controller & XT/AT System Control Ports.
///
/// Handles I/O Ports:
///   0x60 – Data Port (Read: Key/Command Output Buffer, Write: Keyboard/Controller Input)
///   0x61 – System Control Port / PPI Port B (DRAM refresh toggle & Speaker Gate)
///   0x64 – Status/Command Port
/// </summary>
public class Keyboard8042
{
    private readonly CPU _cpu;
    private readonly Pic8259 _pic;
    private readonly Pit8253 _pit;

    private readonly Queue<byte> _outputBuffer = new();
    private byte _commandByte = 0x47; // Default: IRQ1 enabled, translation enabled
    private byte _port61Value = 0x00;

    // Command state tracking
    private bool _expectingCommandByte = false;
    private bool _expectingOutputPortByte = false;

    // Dynamic DRAM refresh toggle fallback for POST timing loops
    private bool _refreshToggle = false;

    // Status Register Bits (Port 0x64 Read)
    private const byte STATUS_OUTPUT_FULL = 0x01;
    private const byte STATUS_INPUT_FULL = 0x02;
    private const byte STATUS_SYS_FLAG = 0x04; // 1 = Passed POST
    private const byte STATUS_UNLOCKED = 0x10; // 1 = Keyboard unlocked

    public Keyboard8042(CPU cpu, Pic8259 pic, Pit8253 pit)
    {
        _cpu = cpu;
        _pic = pic;
        _pit = pit;

        cpu.Bus.RegisterIoRead(0x60, ReadPort60);
        cpu.Bus.RegisterIoWrite(0x60, WritePort60);
        cpu.Bus.RegisterIoRead(0x61, ReadPort61);
        cpu.Bus.RegisterIoWrite(0x61, WritePort61);
        cpu.Bus.RegisterIoRead(0x64, ReadPort64);
        cpu.Bus.RegisterIoWrite(0x64, WritePort64);
    }

    #region I/O Port Handlers

    /// <summary>
    /// Port 0x60 (Read): Returns the oldest byte from the Output Buffer.
    /// Reading pops the buffer and signals IRQ1 if more bytes remain.
    /// </summary>
    public byte ReadPort60()
    {
        if (_outputBuffer.Count == 0)
            return 0x00;

        byte data = _outputBuffer.Dequeue();

        // If more bytes remain in buffer, signal next IRQ1 tick
        if (_outputBuffer.Count > 0 && (_commandByte & 0x01) != 0)
        {
            _pic.RaiseIrq(1);
        }

        return data;
    }

    /// <summary>
    /// Port 0x60 (Write): Parameter data to controller or keyboard device.
    /// </summary>
    public void WritePort60(byte data)
    {
        if (_expectingCommandByte)
        {
            _commandByte = data;
            _expectingCommandByte = false;
            return;
        }

        if (_expectingOutputPortByte)
        {
            _expectingOutputPortByte = false;
            // Handle output port write (Bit 1 = A20 gate, Bit 0 = System reset)
            return;
        }

        // Handle standard keyboard commands
        switch (data)
        {
            case 0xFF: // Reset keyboard
                EnqueueResponse(0xFA); // ACK
                EnqueueResponse(0xAA); // Self-test passed
                break;

            case 0xF2: // Read ID
                EnqueueResponse(0xFA); // ACK
                EnqueueResponse(0xAB); // Regular ID byte 1
                EnqueueResponse(0x83); // Regular ID byte 2
                break;

            case 0xF4: // Enable scanning
                EnqueueResponse(0xFA); // ACK
                break;

            default:
                EnqueueResponse(0xFA); // Default ACK
                break;
        }
    }

    /// <summary>
    /// Port 0x61 (Read): PPI Port B / System Control.
    /// Preserves software latch bits, overlays live refresh status on bit 4,
    /// and checks PIT Channel 2 on bit 5.
    /// </summary>
    public byte ReadPort61()
    {
        // Preserve base latch while masking off lower control bits
        byte val = (byte)(_port61Value & 0xFC);

        // Bit 4: PIT Channel 1 output (DRAM refresh toggle)
        if (_pit.Channel1Out)
            val |= 0x10;

        // Bit 5: PIT Channel 2 output (Speaker timer output)
        if (_pit.Channel2Out)
            val |= 0x20;

        return val;
    }

    /// <summary>
    /// Port 0x61 (Write): Updates control bits. Bit 7 toggle clears keyboard latch.
    /// </summary>
    public void WritePort61(byte data)
    {
        _port61Value = data;

        bool gate2 = (data & 0x01) != 0;
        _pit.SetGate(2, gate2);

        // Bit 7 transition resets keyboard output buffer on XT systems
        if ((data & 0x80) != 0 && _outputBuffer.Count > 0)
        {
            _outputBuffer.Clear();
        }
    }

    /// <summary>
    /// Port 0x64 (Read): Controller Status Register.
    /// </summary>
    public byte ReadPort64()
    {
        byte status = (byte)(STATUS_SYS_FLAG | STATUS_UNLOCKED);

        if (_outputBuffer.Count > 0)
            status |= STATUS_OUTPUT_FULL;

        return status;
    }

    /// <summary>
    /// Port 0x64 (Write): Send Command to 8042 Controller.
    /// </summary>
    public void WritePort64(byte command)
    {
        _expectingCommandByte = false;
        _expectingOutputPortByte = false;

        switch (command)
        {
            case 0x20: // Read Command Byte
                EnqueueResponse(_commandByte);
                break;

            case 0x60: // Write Command Byte (Next write to 0x60 sets command byte)
                _expectingCommandByte = true;
                break;

            case 0xD1: // Write Output Port (Next write to 0x60 sets output port bits)
                _expectingOutputPortByte = true;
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

            case 0xFE: // Pulse System Reset
                _cpu.Reset();
                break;

            default:
                break;
        }
    }

    #endregion

    #region Key Event Injection & IRQ Signaling

    /// <summary>
    /// Enqueues raw scan code into output buffer and raises IRQ1 on PIC.
    /// </summary>
    public void SendScanCode(byte scanCode)
    {
        _outputBuffer.Enqueue(scanCode);

        // Raise IRQ1 if keyboard interrupts are enabled in command byte
        if ((_commandByte & 0x01) != 0)
        {
            _pic.RaiseIrq(1);
        }
    }

    /// <summary>
    /// Inject Key Down (Make Code).
    /// </summary>
    public void KeyDown(ConsoleKey key)
    {
        byte makeCode = GetXtScanCode(key);
        if (makeCode != 0)
        {
            SendScanCode(makeCode);
        }
    }

    /// <summary>
    /// Inject Key Up (Break Code).
    /// </summary>
    public void KeyUp(ConsoleKey key)
    {
        byte makeCode = GetXtScanCode(key);
        if (makeCode != 0)
        {
            SendScanCode((byte)(makeCode | 0x80));
        }
    }

    /// <summary>
    /// Inject key press (Make + Break).
    /// </summary>
    public void InjectKeyPress(ConsoleKey key)
    {
        KeyDown(key);
        KeyUp(key);
    }

    private void EnqueueResponse(byte b)
    {
        _outputBuffer.Enqueue(b);
        if ((_commandByte & 0x01) != 0)
        {
            _pic.RaiseIrq(1);
        }
    }

    private static byte GetXtScanCode(ConsoleKey key) => key switch
    {
        ConsoleKey.Escape => 0x01,
        ConsoleKey.D1 => 0x02,
        ConsoleKey.D2 => 0x03,
        ConsoleKey.D3 => 0x04,
        ConsoleKey.D4 => 0x05,
        ConsoleKey.D5 => 0x06,
        ConsoleKey.D6 => 0x07,
        ConsoleKey.D7 => 0x08,
        ConsoleKey.D8 => 0x09,
        ConsoleKey.D9 => 0x0A,
        ConsoleKey.D0 => 0x0B,
        ConsoleKey.Backspace => 0x0E,
        ConsoleKey.Tab => 0x0F,
        ConsoleKey.Q => 0x10,
        ConsoleKey.W => 0x11,
        ConsoleKey.E => 0x12,
        ConsoleKey.R => 0x13,
        ConsoleKey.T => 0x14,
        ConsoleKey.Y => 0x15,
        ConsoleKey.U => 0x16,
        ConsoleKey.I => 0x17,
        ConsoleKey.O => 0x18,
        ConsoleKey.P => 0x19,
        ConsoleKey.Enter => 0x1C,
        ConsoleKey.A => 0x1E,
        ConsoleKey.S => 0x1F,
        ConsoleKey.D => 0x20,
        ConsoleKey.F => 0x21,
        ConsoleKey.G => 0x22,
        ConsoleKey.H => 0x23,
        ConsoleKey.J => 0x24,
        ConsoleKey.K => 0x25,
        ConsoleKey.L => 0x26,
        ConsoleKey.Z => 0x2C,
        ConsoleKey.X => 0x2D,
        ConsoleKey.C => 0x2E,
        ConsoleKey.V => 0x2F,
        ConsoleKey.B => 0x30,
        ConsoleKey.N => 0x31,
        ConsoleKey.M => 0x32,
        ConsoleKey.Spacebar => 0x39,
        _ => 0x00
    };

    #endregion
}
