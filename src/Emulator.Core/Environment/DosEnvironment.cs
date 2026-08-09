using Emulator.System._8088;

namespace Emulator.Environment;

public class DosEnvironment
{
    private readonly CPU _cpu;
    private readonly Action<char>? _outputSink;
    private VideoState? _video;

    public byte ExitCode { get; private set; }
    public bool ProcessTerminated { get; private set; }

    private const ushort BDA_SEGMENT    = 0x0040;
    private const ushort BDA_BUFFER_HEAD = 0x001A;
    private const ushort BDA_BUFFER_TAIL = 0x001C;
    private const ushort BDA_BUFFER_START = 0x001E;
    private const ushort BDA_BUFFER_END  = 0x003E;

    public DosEnvironment(CPU cpu, Action<char>? outputSink = null, VideoState? video = null)
    {
        _cpu = cpu;
        _outputSink = outputSink;
        _video = video;
        _cpu.RegisterInterruptHandler(0x10, HandleInt10);
        _cpu.RegisterInterruptHandler(0x16, HandleInt16);
        _cpu.RegisterInterruptHandler(0x21, HandleInt21);
    }

    /// <summary>
    /// INT 10h — BIOS Video Services.
    /// AH=00h : Set video mode (mode in AL).
    /// AH=0Ch : Write graphics pixel. BH=page, AL=colour, CX=x, DX=y.
    /// </summary>
    private bool HandleInt10()
    {
        if (_video == null) return false;

        switch (_cpu.Registers.AH)
        {
            case 0x00: // Set video mode
                _video.SetMode(_cpu.Registers.AL);
                return true;

            case 0x0C: // Write pixel
            {
                if (!_video.IsGraphicsMode) return true;
                ushort x   = _cpu.Registers.CX;
                ushort y   = _cpu.Registers.DX;
                byte   col = _cpu.Registers.AL;
                if (x >= VideoState.Mode13Width || y >= VideoState.Mode13Height) return true;
                uint addr = VideoState.VideoRamBase + (uint)(y * VideoState.Mode13Width + x);
                _cpu.Bus.WriteByte(addr, col);
                return true;
            }

            default:
                return false;
        }
    }

    /// <summary>
    /// INT 16h — BIOS Keyboard Services.
    /// AH=00h: Read character (blocking). Returns scan code in AH, ASCII in AL.
    /// AH=01h: Check if key available. Sets ZF=1 if none.
    /// </summary>
    private bool HandleInt16()
    {
        switch (_cpu.Registers.AH)
        {
            case 0x00: // Read character — retry next step if buffer empty
            {
                if (!TryDequeueFromBda(out ushort word))
                {
                    RetryInterrupt();
                    return true;
                }

                _cpu.Registers.AL = (byte)(word & 0xFF);
                _cpu.Registers.AH = (byte)((word >> 8) & 0xFF);
                return true;
            }
            case 0x01: // Peek — non-blocking
            {
                if (TryPeekBda(out ushort word))
                {
                    _cpu.Registers.AL = (byte)(word & 0xFF);
                    _cpu.Registers.AH = (byte)((word >> 8) & 0xFF);
                    _cpu.Registers.SetFlag(CpuFlags.Zero, false);
                }
                else
                {
                    _cpu.Registers.SetFlag(CpuFlags.Zero, true);
                }
                return true;
            }
            default:
                return false;
        }
    }

    private bool HandleInt21()
    {
        byte function = _cpu.Registers.AH;

        switch (function)
        {
            case 0x01: // Read Character with Echo — retry next step if buffer empty
            {
                if (!TryDequeueFromBda(out ushort word))
                {
                    RetryInterrupt();
                    return true;
                }

                byte ascii = (byte)(word & 0xFF);
                _cpu.Registers.AL = ascii;
                WriteChar(ascii); // echo to screen
                return true;
            }

            case 0x02: // Display Character
                WriteChar(_cpu.Registers.DL);
                _cpu.Registers.AL = _cpu.Registers.DL; // Real DOS sets AL = DL
                return true;

            case 0x09: // Display String ($ terminated)
                WriteString(_cpu.Registers.DS, _cpu.Registers.DX);
                _cpu.Registers.AL = 0x24; // Real DOS sets AL = '$' (0x24)
                return true;

            case 0x4C: // Terminate Process With Return Code
                ExitCode = _cpu.Registers.AL;
                ProcessTerminated = true;
                _cpu.IsHalted = true;
                return true;

            default:
                Console.WriteLine($"[DOS INT 21h] Unhandled function AH=0x{function:X2}");
                return false; // Fall back to IVT real-mode vector if present
        }
    }

    private void WriteChar(byte ch)
    {
        if (_outputSink != null)
            _outputSink((char)ch);
        else
            Console.Write((char)ch);
    }

    private void WriteString(ushort segment, ushort offset)
    {
        uint currentAddress = InstructionDecoder.CalculatePhysicalAddress(segment, offset);

        while (true)
        {
            byte b = _cpu.Bus.ReadByte(currentAddress++);
            if (b == '$') break;
            if (_outputSink != null)
                _outputSink((char)b);
            else
                Console.Write((char)b);
        }
    }
    /// <summary>
    /// Rewinds IP by 2 bytes (the size of INT xx) so the CPU re-executes
    /// the same INT instruction next step. This lets hardware IRQs be
    /// delivered in between, avoiding a deadlock when waiting for input.
    /// </summary>
    private void RetryInterrupt() =>
        _cpu.Registers.IP -= 2;

    private bool TryDequeueFromBda(out ushort word)
    {
        uint headAddr = InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_HEAD);
        uint tailAddr = InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_TAIL);

        ushort head = _cpu.Bus.ReadWord(headAddr);
        ushort tail = _cpu.Bus.ReadWord(tailAddr);

        if (head == tail) { word = 0; return false; } // buffer empty

        word = _cpu.Bus.ReadWord(InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, head));
        ushort nextHead = (ushort)(head + 2);
        if (nextHead >= BDA_BUFFER_END) nextHead = BDA_BUFFER_START;
        _cpu.Bus.WriteWord(headAddr, nextHead);
        return true;
    }

    private bool TryPeekBda(out ushort word)
    {
        uint headAddr = InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_HEAD);
        uint tailAddr = InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, BDA_BUFFER_TAIL);

        ushort head = _cpu.Bus.ReadWord(headAddr);
        ushort tail = _cpu.Bus.ReadWord(tailAddr);

        if (head == tail) { word = 0; return false; }

        word = _cpu.Bus.ReadWord(InstructionDecoder.CalculatePhysicalAddress(BDA_SEGMENT, head));
        return true;
    }
}
