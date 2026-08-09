using System.Text;
using Emulator.System._8088;
using Silk.NET.SDL;
using Rectangle = Silk.NET.Maths.Rectangle<int>;
using SysThread = System.Threading.Thread;

namespace Emulator.Display;

/// <summary>
/// SDL2-based debug display for the 8088 emulator.
///
/// Layout (character grid, Cols wide × TotalRows tall):
///   Row  0     : title bar
///   Row  1     : Cycles + CS:IP
///   Rows 2-3   : General-purpose + segment registers
///   Row  4     : Flags
///   Row  5     : section header — ASSEMBLY
///   Rows 6-13  : last 8 decoded instructions
///   Row 14     : section header — OUTPUT
///   Rows 15-20 : application output (6 lines)
///   Row 21     : section header — MEMORY
///   Rows 22-25 : memory dump (4 × 16 bytes)
///   Row 26     : bottom border
/// </summary>
public unsafe class EmulatorDisplay : IDisposable
{
    // ── Layout constants ──────────────────────────────────────────────────────
    private const int Cols      = 96;
    private const int AsmLines  = 8;
    private const int OutLines  = 6;
    private const int MemLines  = 4;

    private const int RowTitle    = 0;
    private const int RowCycles   = 1;
    private const int RowRegsGP   = 2;
    private const int RowRegsSeg  = 3;
    private const int RowFlags    = 4;
    private const int RowAsmHdr   = 5;
    private const int RowAsmStart = 6;
    private const int RowOutHdr   = RowAsmStart + AsmLines;    // 14
    private const int RowOutStart = RowOutHdr + 1;             // 15
    private const int RowMemHdr   = RowOutStart + OutLines;    // 21
    private const int RowMemStart = RowMemHdr + 1;             // 22
    private const int RowBottom   = RowMemStart + MemLines;    // 26
    private const int TotalRows   = RowBottom + 1;             // 27

    private const int Scale = 2;
    private const int CellW = BitmapFont.CharW * Scale;
    private const int CellH = BitmapFont.CharH * Scale;

    private static readonly int WinW = Cols * CellW;
    private static readonly int WinH = TotalRows * CellH;

    // ── Colours (0xAARRGGBB) ─────────────────────────────────────────────────
    private static readonly uint ColBg         = 0xFF0D0D0D;
    private static readonly uint ColBar        = 0xFF1A3A55;
    private static readonly uint ColTitle      = 0xFFCCCCCC;
    private static readonly uint ColRegs       = 0xFFCCCCCC;
    private static readonly uint ColFlagOn     = 0xFFFFFFFF;
    private static readonly uint ColFlagOff    = 0xFF444466;
    private static readonly uint ColAsmNormal  = 0xFF7799AA;
    private static readonly uint ColAsmCurrent = 0xFFFFFF00;
    private static readonly uint ColOutput     = 0xFF44FF44;
    private static readonly uint ColMemAddr    = 0xFF777777;
    private static readonly uint ColMemHex     = 0xFFCCCCCC;
    private static readonly uint ColMemAscii   = 0xFF55AAFF;

    // ── SDL resources ─────────────────────────────────────────────────────────
    private readonly Sdl _sdl;
    private Window*      _window;
    private Renderer*    _renderer;

    // ── Emulator references ───────────────────────────────────────────────────
    private readonly CPU _cpu;
    private readonly IBus _bus;
    private readonly SimpleDisassembler _dasm;

    // ── Data ──────────────────────────────────────────────────────────────────
    private readonly Queue<string> _asmHistory  = new();
    private readonly Queue<string> _outputLines = new();
    private string _currentOutputLine = "";
    private readonly object _lock = new();

    public bool ShouldQuit { get; private set; }
    private bool _initialized;

    // ── Construction ─────────────────────────────────────────────────────────

    public EmulatorDisplay(CPU cpu, IBus bus)
    {
        _cpu  = cpu;
        _bus  = bus;
        _dasm = new SimpleDisassembler(bus);
        _sdl  = Sdl.GetApi();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Initialize()
    {
        _sdl.Init(Sdl.InitVideo | Sdl.InitEvents);

        _window = _sdl.CreateWindow(
            "8088 Emulator",
            Sdl.WindowposCentered, Sdl.WindowposCentered,
            WinW, WinH,
            (uint)WindowFlags.Shown);

        _renderer = _sdl.CreateRenderer(_window, -1,
            (uint)(RendererFlags.Accelerated | RendererFlags.Presentvsync));

        _initialized = true;
    }

    /// <summary>
    /// Runs the SDL event + render loop on the calling thread until quit or CPU halts.
    /// Must be called from the main thread. Blocks until the window is closed.
    /// </summary>
    public void Run(Keyboard8042 keyboard)
    {
        while (!ShouldQuit && !_cpu.IsHalted)
        {
            Event e;
            while (_sdl.PollEvent(&e) != 0)
            {
                switch ((EventType)e.Type)
                {
                    case EventType.Quit:
                        ShouldQuit = true;
                        break;

                    case EventType.Keydown:
                        keyboard.InjectSdlScancode(e.Key.Keysym.Scancode);
                        break;
                }
            }

            Render();
            SysThread.Sleep(1);
        }
    }

    /// <summary>Record one CPU step. Call from the CPU thread.</summary>
    public void OnStep()
    {
        if (!_initialized) return;
        RecordInstruction();
    }

    /// <summary>
    /// Pump SDL events. Returns false when the window is closed.
    /// Call from the main thread each iteration.
    /// </summary>
    public bool PollEvents()
    {
        Event e;
        while (_sdl.PollEvent(&e) != 0)
        {
            if ((EventType)e.Type == EventType.Quit)
            {
                ShouldQuit = true;
                return false;
            }
        }
        return true;
    }

    /// <summary>Feed a character from the guest program (INT 21h output).</summary>
    public void WriteOutputChar(char ch)
    {
        lock (_lock)
        {
            if (ch == '\n' || ch == '\r')
                FlushOutputLine();
            else
            {
                _currentOutputLine += ch;
                if (_currentOutputLine.Length >= Cols - 2)
                    FlushOutputLine();
            }
        }
    }

    public void Dispose()
    {
        if (_renderer != null) _sdl.DestroyRenderer(_renderer);
        if (_window   != null) _sdl.DestroyWindow(_window);
        _sdl.Quit();
        _sdl.Dispose();
        GC.SuppressFinalize(this);
    }

    // ── Instruction recording ─────────────────────────────────────────────────

    private void RecordInstruction()
    {
        string mnemonic = _dasm.Decode(_cpu.Registers.CS, _cpu.Registers.IP, out _);
        string line = $"{_cpu.Registers.CS:X4}:{_cpu.Registers.IP:X4}  {mnemonic}";
        _asmHistory.Enqueue(line);
        while (_asmHistory.Count > AsmLines)
            _asmHistory.Dequeue();
    }

    // ── Full render ───────────────────────────────────────────────────────────

    private void Render()
    {
        lock (_lock)
        {
            SetColor(ColBg);
            _sdl.RenderClear(_renderer);

            DrawTitleBar();
            DrawStatusSection();
            DrawSectionHeader(RowAsmHdr,  "ASSEMBLY");
            DrawAssemblySection();
            DrawSectionHeader(RowOutHdr,  "OUTPUT");
            DrawOutputSection();
            DrawSectionHeader(RowMemHdr,  "MEMORY");
            DrawMemorySection();
            FillRow(RowBottom, ColBar);

            _sdl.RenderPresent(_renderer);
        }
    }

    // ── Section renderers ─────────────────────────────────────────────────────

    private void DrawTitleBar()
    {
        FillRow(RowTitle, ColBar);
        string title = "─── 8088 EMULATOR ───";
        DrawStr(RowTitle, (Cols - title.Length) / 2, title, ColTitle);
    }

    private void DrawStatusSection()
    {
        var r = _cpu.Registers;

        DrawStr(RowCycles, 1,
            $"Cycles: {_cpu.CycleCount,-14}  CS:IP: {r.CS:X4}:{r.IP:X4}", ColRegs);

        DrawStr(RowRegsGP, 1,
            $"AX:{r.AX:X4} BX:{r.BX:X4} CX:{r.CX:X4} DX:{r.DX:X4}  " +
            $"SP:{r.SP:X4} BP:{r.BP:X4} SI:{r.SI:X4} DI:{r.DI:X4}", ColRegs);

        DrawStr(RowRegsSeg, 1,
            $"CS:{r.CS:X4} DS:{r.DS:X4} SS:{r.SS:X4} ES:{r.ES:X4}  IP:{r.IP:X4}", ColRegs);

        DrawFlags(RowFlags, r.Flags);
    }

    private void DrawFlags(int row, CpuFlags f)
    {
        int col = 1;
        DrawStr(row, col, "Flags:", ColRegs); col += 7;
        col = DrawFlag(row, col, "OF", f.HasFlag(CpuFlags.Overflow));
        col = DrawFlag(row, col, "DF", f.HasFlag(CpuFlags.Direction));
        col = DrawFlag(row, col, "IF", f.HasFlag(CpuFlags.Interrupt));
        col = DrawFlag(row, col, "TF", f.HasFlag(CpuFlags.Trap));
        col = DrawFlag(row, col, "SF", f.HasFlag(CpuFlags.Sign));
        col = DrawFlag(row, col, "ZF", f.HasFlag(CpuFlags.Zero));
        col = DrawFlag(row, col, "AF", f.HasFlag(CpuFlags.Auxiliary));
        col = DrawFlag(row, col, "PF", f.HasFlag(CpuFlags.Parity));
              DrawFlag(row, col, "CF", f.HasFlag(CpuFlags.Carry));
    }

    private int DrawFlag(int row, int col, string name, bool on)
    {
        DrawStr(row, col, name, on ? ColFlagOn : ColFlagOff);
        return col + name.Length + 1;
    }

    private void DrawAssemblySection()
    {
        var lines = _asmHistory.ToArray();
        for (int i = 0; i < AsmLines; i++)
        {
            int srcIdx = lines.Length - AsmLines + i;
            string text = srcIdx >= 0 ? lines[srcIdx] : "";
            bool isCurrent = i == AsmLines - 1 && lines.Length > 0;
            DrawStr(RowAsmStart + i, 1, text, isCurrent ? ColAsmCurrent : ColAsmNormal);
        }
    }

    private void DrawOutputSection()
    {
        string[] completed = _outputLines.ToArray();
        var view = new string[OutLines];
        int vi = OutLines - 1;
        view[vi--] = _currentOutputLine;
        for (int i = completed.Length - 1; i >= 0 && vi >= 0; i--, vi--)
            view[vi] = completed[i];

        for (int i = 0; i < OutLines; i++)
            DrawStr(RowOutStart + i, 1, view[i] ?? "", ColOutput);
    }

    private void DrawMemorySection()
    {
        uint baseAddr = InstructionDecoder.CalculatePhysicalAddress(_cpu.Registers.CS, _cpu.Registers.IP);
        baseAddr &= 0xFFFF0u;

        for (int row = 0; row < MemLines; row++)
        {
            uint rowAddr = baseAddr + (uint)(row * 16);
            var sb = new StringBuilder();
            sb.Append($"{rowAddr:X5}  ");
            int hexStart = sb.Length;

            for (int b = 0; b < 16; b++)
            {
                sb.Append($"{_bus.ReadByte(rowAddr + (uint)b):X2}");
                sb.Append(b == 7 ? '-' : ' ');
            }
            sb.Append(' ');
            int asciiStart = sb.Length;

            for (int b = 0; b < 16; b++)
            {
                byte bv = _bus.ReadByte(rowAddr + (uint)b);
                sb.Append(bv is >= 32 and < 127 ? (char)bv : '.');
            }

            string line = sb.ToString();
            int hexEnd = asciiStart - 1;

            DrawStr(RowMemStart + row, 1, line[..Math.Min(7, line.Length)], ColMemAddr);
            if (hexEnd > 7 && line.Length > 7)
                DrawStr(RowMemStart + row, 8, line[7..Math.Min(hexEnd, line.Length)], ColMemHex);
            if (line.Length > asciiStart)
                DrawStr(RowMemStart + row, 8 + (hexEnd - 7), line[asciiStart..], ColMemAscii);
        }
    }

    private void DrawSectionHeader(int row, string label)
    {
        FillRow(row, ColBar);
        DrawStr(row, (Cols - label.Length) / 2, label, ColTitle);
    }

    // ── Drawing primitives ────────────────────────────────────────────────────

    private void FillRow(int row, uint color)
    {
        SetColor(color);
        var rect = new Rectangle(0, row * CellH, WinW, CellH);
        _sdl.RenderFillRect(_renderer, &rect);
    }

    private void DrawStr(int row, int col, string text, uint color)
    {
        int limit = Math.Min(text.Length, Cols - col);
        for (int i = 0; i < limit; i++)
            DrawGlyph(row, col + i, text[i], color);
    }

    private void DrawGlyph(int row, int col, char c, uint color)
    {
        if (c < 0x20 || c > 0x7E) c = ' ';
        var glyph = BitmapFont.GetGlyph(c);

        byte r = (byte)((color >> 16) & 0xFF);
        byte g = (byte)((color >>  8) & 0xFF);
        byte b = (byte)( color        & 0xFF);

        _sdl.SetRenderDrawColor(_renderer, r, g, b, 255);

        int px = col * CellW;
        int py = row * CellH;

        for (int gy = 0; gy < BitmapFont.CharH; gy++)
        {
            byte bits = glyph[gy];
            for (int gx = 0; gx < BitmapFont.CharW; gx++)
            {
                if ((bits & (0x80 >> gx)) != 0)
                {
                    var rect = new Rectangle(px + gx * Scale, py + gy * Scale, Scale, Scale);
                    _sdl.RenderFillRect(_renderer, &rect);
                }
            }
        }
    }

    private void SetColor(uint argb)
    {
        _sdl.SetRenderDrawColor(_renderer,
            (byte)((argb >> 16) & 0xFF),
            (byte)((argb >>  8) & 0xFF),
            (byte)( argb        & 0xFF),
            (byte)((argb >> 24) & 0xFF));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void FlushOutputLine()
    {
        _outputLines.Enqueue(_currentOutputLine);
        _currentOutputLine = "";
        while (_outputLines.Count > OutLines)
            _outputLines.Dequeue();
    }
}
