namespace Emulator.System._8088;

/// <summary>
/// Intel 8253/8254 Programmable Interval Timer.
///
/// Three independent channels:
///   Channel 0 – system timer  → fires IRQ0 on underflow
///   Channel 1 – DRAM refresh  → toggles port 0x61 bit 4
///   Channel 2 – PC speaker    → toggles port 0x61 bit 5
///
/// I/O ports:
///   0x40 – Channel 0 data (read/write)
///   0x41 – Channel 1 data (read/write)
///   0x42 – Channel 2 data (read/write)
///   0x43 – Control word    (write only)
/// </summary>
public class Pit8253
{
    private readonly PitChannel[] _channels = new PitChannel[3];
    private int _cycleAccumulator;

    /// <summary>
    /// Invoked when channel 0 counts down to zero (IRQ0 source).
    /// </summary>
    public Action? Channel0Out { get; set; }

    /// <summary>
    /// Current output level of channel 1 (DRAM refresh toggle).
    /// </summary>
    public bool Channel1Out => _channels[1].Out;

    /// <summary>
    /// Current output level of channel 2 (speaker timer output).
    /// </summary>
    public bool Channel2Out => _channels[2].Out;

    public Pit8253(IBus bus, Pic8259 pic)
    {
        for (int i = 0; i < 3; i++)
            _channels[i] = new PitChannel();

        // Seed channel 1 with default DRAM refresh rate (reload = 18)
        _channels[1].Configure(rl: 1, mode: 2, bcd: false);
        _channels[1].Write(18);

        // Seed channel 2 with default square wave
        _channels[2].Configure(rl: 3, mode: 3, bcd: false);
        _channels[2].Write(0x33); // LSB
        _channels[2].Write(0x05); // MSB

        Channel0Out = () => pic.RaiseIrq(0);

        bus.RegisterIoWrite(0x40, v => WriteChannel(0, v));
        bus.RegisterIoWrite(0x41, v => WriteChannel(1, v));
        bus.RegisterIoWrite(0x42, v => WriteChannel(2, v));
        bus.RegisterIoWrite(0x43, WriteControl);
        bus.RegisterIoRead(0x40, () => ReadChannel(0));
        bus.RegisterIoRead(0x41, () => ReadChannel(1));
        bus.RegisterIoRead(0x42, () => ReadChannel(2));
    }

    // ── I/O Handlers ─────────────────────────────────────────────────────────

    public void WriteChannel(int channel, byte value) => _channels[channel].Write(value);

    public byte ReadChannel(int channel) => _channels[channel].Read();

    public void WriteControl(byte value)
    {
        int channel = (value >> 6) & 0x03;
        if (channel == 3) return; // Read-back command (8254 only)

        int rl = (value >> 4) & 0x03;
        int mode = (value >> 1) & 0x07;
        bool bcd = (value & 0x01) != 0;

        if (rl == 0)
        {
            _channels[channel].Latch();
        }
        else
        {
            _channels[channel].Configure(rl, mode, bcd);
        }
    }

    // ── Clock & Timing ───────────────────────────────────────────────────────

    /// <summary>
    /// Advance the PIT clock based on elapsed CPU cycles.
    /// (1 PIT clock tick occurs every 4 CPU cycles at 4.77 MHz).
    /// </summary>
    public void Step(ulong cpuCycles)
    {
        _cycleAccumulator += (int)cpuCycles;
        while (_cycleAccumulator >= 4)
        {
            _cycleAccumulator -= 4;
            TickOneClock();
        }
    }

    /// <summary>
    /// Advance all channels by one PIT clock tick.
    /// </summary>
    public void Tick() => TickOneClock();

    private void TickOneClock()
    {
        if (_channels[0].Tick())
            Channel0Out?.Invoke();

        _channels[1].Tick();
        _channels[2].Tick();
    }
}

// ─────────────────────────────────────────────────────────────────────────────

internal class PitChannel
{
    private int _reloadValue;
    private int _counter;
    private int _mode;
    private int _rl;
    private bool _bcd;
    private bool _configured;
    private bool _waitingForMsb;
    private bool _mode0Fired;

    // Read/Latch state
    private bool _latched;
    private int _latchedValue;
    private bool _readHigh;

    /// <summary>Actual output pin state (reflected on Port 0x61 bit 5 for Channel 2)</summary>
    public bool Out { get; private set; }

    public void Configure(int rl, int mode, bool bcd)
    {
        _rl = rl;
        _mode = mode & 0x03; // Modes 6 & 7 alias to 2 & 3
        _bcd = bcd;
        _waitingForMsb = false;
        _readHigh = false;
        _latched = false;
        _configured = true;
        _mode0Fired = false;
        Out = true;
    }

    public void Latch()
    {
        if (!_latched)
        {
            _latchedValue = _counter;
            _latched = true;
            _readHigh = false;
        }
    }

    public void Write(byte value)
    {
        if (!_configured) return;

        switch (_rl)
        {
            case 1: // LSB only
                _reloadValue = value;
                Reload();
                break;

            case 2: // MSB only
                _reloadValue = value << 8;
                Reload();
                break;

            case 3: // LSB then MSB
                if (!_waitingForMsb)
                {
                    _reloadValue = (_reloadValue & 0xFF00) | value;
                    _waitingForMsb = true;
                }
                else
                {
                    _reloadValue = (_reloadValue & 0x00FF) | (value << 8);
                    _waitingForMsb = false;
                    Reload();
                }
                break;
        }
    }

    private void Reload()
    {
        _counter = (_reloadValue == 0) ? 0x10000 : _reloadValue;
        _mode0Fired = false;

        // Mode 0 output pin drops LOW as soon as a new counter value is loaded
        if (_mode == 0)
            Out = false;
    }

    public byte Read()
    {
        int src = _latched ? _latchedValue : _counter;

        switch (_rl)
        {
            case 1: // LSB only
                if (_latched) _latched = false;
                return (byte)(src & 0xFF);

            case 2: // MSB only
                if (_latched) _latched = false;
                return (byte)((src >> 8) & 0xFF);

            case 3: // LSB then MSB
                if (!_readHigh)
                {
                    _readHigh = true;
                    return (byte)(src & 0xFF);
                }
                else
                {
                    _readHigh = false;
                    if (_latched) _latched = false;
                    return (byte)((src >> 8) & 0xFF);
                }

            default:
                return 0;
        }
    }

    /// <summary>
    /// Decrement counter by one PIT clock tick.
    /// Returns true when output line transitions / fires.
    /// </summary>
    public bool Tick()
    {
        if (!_configured || _waitingForMsb)
            return false;

        // Mode 0: Interrupt / Signal on Terminal Count
        if (_mode == 0)
        {
            if (_mode0Fired)
                return false;

            _counter--;
            if (_counter <= 0)
            {
                _counter = 0;
                _mode0Fired = true;
                Out = true; // Output goes HIGH on terminal count!
                return true;
            }
            return false;
        }

        // Modes 2 & 3: Periodic Rate / Square Wave Generator
        _counter--;
        if (_counter <= 0)
        {
            Reload();
            Out = !Out;
            return true;
        }

        return false;
    }
}
