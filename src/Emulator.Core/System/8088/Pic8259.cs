namespace Emulator.System._8088;

/// <summary>
/// Intel 8259A Programmable Interrupt Controller (master only).
///
/// I/O ports:
///   0x20 – Command  (ICW1 / OCW2 / OCW3)
///   0x21 – Data     (ICW2 / ICW3 / ICW4 / OCW1 mask)
///
/// Initialisation sequence (ICW):
///   ICW1 (port 0x20, bit 4 set)  → starts init, expects ICW2 [, ICW3] [, ICW4]
///   ICW2 (port 0x21)             → interrupt vector base (high 5 bits)
///   ICW3 (port 0x21, if SNGL=0) → slave mask — ignored for single-master 8088
///   ICW4 (port 0x21, if bit 0 of ICW1 set) → 8086/88 mode flag
///
/// After init:
///   OCW1 (port 0x21) → IRQ mask register (1 = masked)
///   OCW2 (port 0x20) → EOI commands
/// </summary>
public class Pic8259
{
    // ── Init state machine ────────────────────────────────────────────────────
    private enum InitStep { Idle, WaitIcw2, WaitIcw3, WaitIcw4 }
    private InitStep _initStep = InitStep.Idle;

    private byte _icw1;
    private byte _vectorBase = 0x08;   // Default PC/XT mapping: IRQ0..7 -> INT 08h..0Fh
    private byte _icw4;

    private bool _needsIcw4;
    private bool _single;       // true = no ICW3

    // ── Runtime registers ─────────────────────────────────────────────────────
    private byte _imr = 0xFF;          // interrupt mask register (OCW1) — 1 = masked
    private byte _isr;          // in-service register
    private byte _irr;          // interrupt request register
    private bool _autoEoi;      // from ICW4 bit 1

    // Compatibility: some BIOS POST timer stubs return with IRET only (no explicit EOI).
    // Keep IRQ0 flowing in that phase by auto-clearing in-service for IRQ0 acknowledges.
    public bool TimerIrq0AutoEoiCompat { get; set; } = true;

    // ── Read mode (OCW3) ──────────────────────────────────────────────────────
    private bool _readIsr;      // false = read IRR, true = read ISR

    public Pic8259(IBus bus)
    {
        bus.RegisterIoWrite(0x20, WriteCommand);
        bus.RegisterIoWrite(0x21, WriteData);
        bus.RegisterIoRead(0x20, ReadCommand);
        bus.RegisterIoRead(0x21, ReadData);
    }

    // ── I/O handlers ─────────────────────────────────────────────────────────

    /// <summary>Write to command port (0x20).</summary>
    public void WriteCommand(byte value)
    {
        if ((value & 0x10) != 0)
        {
            // ICW1 — start initialisation
            _icw1 = value;
            _needsIcw4 = (value & 0x01) != 0;
            _single = (value & 0x02) != 0;
            _imr = 0xFF;
            _isr = 0;
            _irr = 0;
            _autoEoi = false; // Reset Auto-EOI on initialisation
            _initStep = InitStep.WaitIcw2;
            return;
        }

        if (_initStep != InitStep.Idle)
            return; // unexpected — ignore

        if ((value & 0x08) != 0)
        {
            // OCW3
            if ((value & 0x03) == 0x02) _readIsr = false; // read IRR
            if ((value & 0x03) == 0x03) _readIsr = true;  // read ISR
            return;
        }

        // OCW2 — EOI / priority commands
        if ((value & 0xE0) == 0x20) // non-specific EOI
        {
            // Clear the highest-priority (lowest bit index) ISR bit
            for (int i = 0; i < 8; i++)
            {
                if ((_isr & (1 << i)) != 0)
                {
                    _isr &= (byte)~(1 << i);
                    break;
                }
            }
        }
        else if ((value & 0xE0) == 0x60) // specific EOI
        {
            int irq = value & 0x07;
            _isr &= (byte)~(1 << irq);
        }
    }

    /// <summary>Read from command port (0x20).</summary>
    public byte ReadCommand() => _readIsr ? _isr : _irr;

    /// <summary>Write to data port (0x21) — ICW2/3/4 or OCW1.</summary>
    public void WriteData(byte value)
    {
        switch (_initStep)
        {
            case InitStep.WaitIcw2:
                _vectorBase = (byte)(value & 0xF8); // high 5 bits
                _initStep = _single ? (_needsIcw4 ? InitStep.WaitIcw4 : InitStep.Idle)
                                      : InitStep.WaitIcw3;
                return;

            case InitStep.WaitIcw3:
                // ICW3 — slave/master config; we only need to consume the byte
                _initStep = _needsIcw4 ? InitStep.WaitIcw4 : InitStep.Idle;
                return;

            case InitStep.WaitIcw4:
                _icw4 = value;
                _autoEoi = (value & 0x02) != 0;
                _initStep = InitStep.Idle;
                return;

            default:
                // OCW1 — interrupt mask
                _imr = value;
                return;
        }
    }

    /// <summary>Read from data port (0x21) — returns IMR.</summary>
    public byte ReadData() => _imr;

    // ── Priority Masking Helper ───────────────────────────────────────────────

    /// <summary>
    /// Calculates a bitmask of IRQ lines allowed to interrupt based on 
    /// standard 8259A Fully Nested Mode.
    /// </summary>
    private byte GetEligibleMask()
    {
        if (_isr == 0)
            return 0xFF; // All IRQs eligible if none are in service

        // Find the highest-priority (lowest bit index) IRQ currently in service
        int highestInServiceBit = 0;
        while (highestInServiceBit < 8 && (_isr & (1 << highestInServiceBit)) == 0)
        {
            highestInServiceBit++;
        }

        // Only IRQs with index strictly less than highestInServiceBit can nested-interrupt
        return (byte)((1 << highestInServiceBit) - 1);
    }

    // ── IRQ interface ─────────────────────────────────────────────────────────

    /// <summary>
    /// Assert an IRQ line (0–7). Call from the device that generated the interrupt.
    /// </summary>
    public void RaiseIrq(int irq)
    {
        if (irq >= 0 && irq < 8)
        {
            _irr |= (byte)(1 << irq);
        }
    }

    /// <summary>
    /// De-assert an IRQ line (0–7).
    /// </summary>
    public void LowerIrq(int irq)
    {
        if (irq >= 0 && irq < 8)
        {
            _irr &= (byte)~(1 << irq);
        }
    }

    /// <summary>True if at least one unmasked, eligible IRQ is pending.</summary>
    public bool HasPendingInterrupt
    {
        get
        {
            byte pending = (byte)(_irr & ~_imr & GetEligibleMask());
            return pending != 0;
        }
    }

    /// <summary>
    /// Poll for a pending, unmasked, eligible interrupt according to 8259A priority.
    /// Returns the 8088 interrupt vector if one is pending, or null if none.
    /// Automatically sets the ISR bit (and clears IRR). If auto-EOI is on,
    /// ISR is cleared immediately.
    /// </summary>
    public byte? Acknowledge()
    {
        byte pending = (byte)(_irr & ~_imr & GetEligibleMask());
        if (pending == 0)
            return null;

        for (int i = 0; i < 8; i++)
        {
            int bit = 1 << i;
            if ((pending & bit) == 0)
                continue;

            _irr &= (byte)~bit;
            if (!_autoEoi)
            {
                if (TimerIrq0AutoEoiCompat && i == 0)
                {
                    _isr &= (byte)~bit;
                }
                else
                {
                    _isr |= (byte)bit;
                }
            }

            return (byte)(_vectorBase + i);
        }

        // Spurious interrupt fallback (IRQ7)
        return (byte)(_vectorBase + 7);
    }
}
