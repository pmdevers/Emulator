using System.Text;
using Emulator.App;
using Emulator.System._8088;
using Silk.NET.SDL;
using Rectangle = Silk.NET.Maths.Rectangle<int>;
using SysThread = System.Threading.Thread;

namespace Emulator.Display;

/// <summary>
/// SDL2-based debug display for the 8088 emulator.
///
/// All display modes share a single window and identical layout:
///
///   ┌─────────────────────────────────────────────────────────────────────────────────────┐
///   │  Row 0  : Title bar                                        (full width)             │
///   │  Row 1  : Cycles + CS:IP                                   (full width)             │
///   │  Row 2  : GP registers                                     (full width)             │
///   │  Row 3  : Segment registers                                (full width)             │
///   │  Row 4  : Flags                                            (full width)             │
///   ├──────────────────────────┬────────────────────────────────────────────────────────  │
///   │                          │  Row 5    : ── ASSEMBLY ──      (cols GfxCols … Cols-1) │
///   │  Graphics viewport       │  Rows 6-13: last 8 asm lines                            │
///   │  (640×400 px, cols 0-39) │  Row 14   : ── OUTPUT ──                                │
///   │  [empty in text mode]    │  Rows 15-20: application output                         │
///   ├──────────────────────────┴────────────────────────────────────────────────────────  │
///   │  Row 21 : ── MEMORY ──                                     (full width)             │
///   │  Rows 22-25 : memory dump                                  (full width)             │
///   │  Row 26 : bottom bar                                       (full width)             │
///   └─────────────────────────────────────────────────────────────────────────────────────┘
///
/// In text/debug-only mode the graphics viewport area is simply left as the
/// background colour; all panel positions remain identical.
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

    // Graphics viewport dimensions in pixels and cells.
    // Mode 13h: 320×200 scaled ×2 → 640×400 px = 40 cols × 25 rows of cells.
    private const int GfxPixelW = VideoState.Mode13Width  * Scale;   // 640
    private const int GfxPixelH = VideoState.Mode13Height * Scale;   // 400
    private const int GfxCols   = GfxPixelW / CellW;                 // 40
    private const int GfxRows   = GfxPixelH / CellH;                 // 25

    // The graphics viewport starts at row RowAsmStart (row 6) so that the five
    // status rows above it span the full window width.
    private const int GfxStartRow = RowAsmStart;  // 6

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
    private static readonly uint ColPostCode   = 0xFFFF8800;
    private static readonly uint ColPostHdr    = 0xFF2A2A00;

    // ── SDL resources ─────────────────────────────────────────────────────────
    private readonly Sdl _sdl;
    private Window*   _window;
    private Renderer* _renderer;
    /// <summary>Points at whichever renderer the drawing helpers should target.</summary>
    private Renderer* _activeRenderer;

    // ── Emulator references ───────────────────────────────────────────────────
    private readonly CPU _cpu;
    private readonly IBus _bus;
    private readonly SimpleDisassembler _dasm;
    private readonly VideoState? _video;

    // ── Data ──────────────────────────────────────────────────────────────────
    private readonly Queue<string> _asmHistory  = new();
    private readonly Lock          _asmHistoryLock = new();
    private readonly Queue<string> _outputLines = new();
    private string _currentOutputLine = "";
    private readonly object _lock = new();

    // ── POST code log ─────────────────────────────────────────────────────────
    private byte   _lastPostCode;
    private readonly List<byte> _postHistory = new();
    private readonly Lock _postLock = new();

    public bool ShouldQuit { get; private set; }
    private bool _initialized;

    // ── Construction ─────────────────────────────────────────────────────────

    public EmulatorDisplay(CPU cpu, IBus bus, VideoState? video = null)
    {
        _cpu   = cpu;
        _bus   = bus;
        _video = video;
        _dasm  = new SimpleDisassembler(bus);
        _sdl   = Sdl.GetApi();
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
            (uint)RendererFlags.Accelerated);

        _activeRenderer = _renderer;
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

    /// <summary>Called when the BIOS writes a POST diagnostic code to port 0x80.</summary>
    public void RecordPostCode(byte code)
    {
        lock (_postLock)
        {
            _lastPostCode = code;
            _postHistory.Add(code);
        }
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
        lock (_asmHistoryLock)
        {
            _asmHistory.Enqueue(line);
            while (_asmHistory.Count > AsmLines)
                _asmHistory.Dequeue();
        }
    }

    // ── Full render ───────────────────────────────────────────────────────────

    private void Render()
    {
        lock (_lock)
        {
            SetColor(ColBg);
            _sdl.RenderClear(_renderer);

            // Draw the debug overlay first (background + text for all regions).
            RenderDebugOverlay();

            // In graphics mode, blit the framebuffer into the viewport rectangle,
            // overwriting only those cells.
            if (_video?.IsGraphicsMode == true)
                RenderGraphics();

            _sdl.RenderPresent(_renderer);
        }
    }

    private void RenderDebugOverlay()
    {
        DrawTitleBar();
        DrawStatusSection();
        DrawSectionHeader(RowAsmHdr, GfxCols, "ASSEMBLY");
        DrawAssemblySection(GfxCols);
        DrawSectionHeader(RowOutHdr, GfxCols, "OUTPUT");
        DrawOutputSection(GfxCols);
        DrawSectionHeader(RowMemHdr, 0, "MEMORY");
        DrawMemorySection();
        FillRow(RowBottom, ColBar);
    }

    // ── Graphics framebuffer renderer ─────────────────────────────────────────

    private void RenderGraphics()
    {
        int startX = 0;
        int startY = GfxStartRow * CellH;

        for (int y = 0; y < VideoState.Mode13Height; y++)
        {
            for (int x = 0; x < VideoState.Mode13Width; x++)
            {
                byte colIdx = _bus.ReadByte(VideoState.VideoRamBase + (uint)(y * VideoState.Mode13Width + x));
                if (colIdx == 0) continue; // skip black pixels
                var (r, g, b) = VideoState.Palette[colIdx];
                _sdl.SetRenderDrawColor(_renderer, r, g, b, 255);
                var rect = new Rectangle(startX + x * Scale, startY + y * Scale, Scale, Scale);
                _sdl.RenderFillRect(_renderer, &rect);
            }
        }
    }

    // ── Section renderers ─────────────────────────────────────────────────────

    private void DrawTitleBar()
    {
        if (_cpu.LastError != null)
        {
            FillRow(RowTitle, 0xFF8B0000u);
            string err = $"HALTED: {_cpu.LastError.Message}";
            DrawStr(RowTitle, Math.Max(0, (Cols - err.Length) / 2), err, ColTitle);
            return;
        }

        FillRow(RowTitle, ColBar);
        string title = "─── 8088 EMULATOR ───";
        DrawStr(RowTitle, (Cols - title.Length) / 2, title, ColTitle);

        // POST code: show current code on the right side of the title bar
        byte post;
        List<byte> history;
        lock (_postLock)
        {
            post    = _lastPostCode;
            history = new List<byte>(_postHistory);
        }

        if (history.Count > 0)
        {
            // Right-align: "POST: 01 02 03 ... [XX]" where XX is current
            int maxHistory = Math.Min(history.Count, 10);
            var sb = new StringBuilder("POST: ");
            int start = history.Count - maxHistory;
            for (int i = start; i < history.Count - 1; i++)
                sb.Append($"{history[i]:X2} ");
            sb.Append($"[{post:X2}]");
            string postStr = sb.ToString();
            DrawStr(RowTitle, Cols - postStr.Length - 1, postStr, ColPostCode);
        }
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

    private void DrawSectionHeader(int row, int startCol, string label)
    {
        FillRowPartial(row, startCol, ColBar);
        int centerCol = startCol + (Cols - startCol - label.Length) / 2;
        DrawStr(row, centerCol, label, ColTitle);
    }

    private void DrawAssemblySection(int startCol)
    {
        ushort cs = _cpu.Registers.CS;
        ushort ip = _cpu.Registers.IP;

        for (int i = 0; i < AsmLines; i++)
        {
            string mnemonic = _dasm.Decode(cs, ip, out int len);
            if (len <= 0) len = 1;

            string text = $"{cs:X4}:{ip:X4}  {mnemonic}";
            bool isCurrent = i == 0;
            DrawStr(RowAsmStart + i, startCol + 1, text, isCurrent ? ColAsmCurrent : ColAsmNormal);

            ip = (ushort)(ip + len);
        }
    }

    private void DrawOutputSection(int startCol)
    {
        string[] completed = _outputLines.ToArray();
        var view = new string[OutLines];
        int vi = OutLines - 1;
        view[vi--] = _currentOutputLine;
        for (int i = completed.Length - 1; i >= 0 && vi >= 0; i--, vi--)
            view[vi] = completed[i];

        for (int i = 0; i < OutLines; i++)
            DrawStr(RowOutStart + i, startCol + 1, view[i] ?? "", ColOutput);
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

    // ── Drawing primitives ────────────────────────────────────────────────────

    /// <summary>Fill an entire row with <paramref name="color"/>.</summary>
    private void FillRow(int row, uint color)
    {
        SetColor(color);
        var rect = new Rectangle(0, row * CellH, WinW, CellH);
        _sdl.RenderFillRect(_activeRenderer, &rect);
    }

    /// <summary>
    /// Fill only the portion of a row from <paramref name="startCol"/> to the
    /// right edge of the window.
    /// </summary>
    private void FillRowPartial(int row, int startCol, uint color)
    {
        SetColor(color);
        int x = startCol * CellW;
        var rect = new Rectangle(x, row * CellH, WinW - x, CellH);
        _sdl.RenderFillRect(_activeRenderer, &rect);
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

        _sdl.SetRenderDrawColor(_activeRenderer, r, g, b, 255);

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
                    _sdl.RenderFillRect(_activeRenderer, &rect);
                }
            }
        }
    }

    private void SetColor(uint argb)
    {
        _sdl.SetRenderDrawColor(_activeRenderer,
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
