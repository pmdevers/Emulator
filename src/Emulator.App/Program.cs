using Emulator.Display;
using Emulator.Environment;
using Emulator.System._8088;

var bus = new Bus();
var cpu = new CPU(bus);
var video = new VideoState();
var pic = new Pic8259(bus);
var pit = new Pit8253(bus, pic);

bool traceIo = string.Equals(global::System.Environment.GetEnvironmentVariable("EMU_TRACE_IO"), "1", StringComparison.Ordinal);
if (traceIo)
{
    bus.TraceIoReads = true;
    bus.TraceIoWrites = true;

    // Leave empty to trace all ports, or add only POST-relevant ports.
    bus.TracedIoPorts.UnionWith([0x40, 0x41, 0x42, 0x43, 0x60, 0x61, 0x64, 0x80, 0x84]);
}

bool traceIvt08 = string.Equals(global::System.Environment.GetEnvironmentVariable("EMU_TRACE_IVT08"), "1", StringComparison.Ordinal);
if (traceIvt08)
    bus.TraceIvt08Writes = true;

ushort lastIvt08Offset = bus.ReadWord(0x20);
ushort lastIvt08Segment = bus.ReadWord(0x22);
if (traceIvt08)
    global::System.Console.WriteLine($"IVT[08] init -> {lastIvt08Segment:X4}:{lastIvt08Offset:X4}");

// Keyboard8042 automatically registers Port 0x60, 0x61, and 0x64 on bus
var keyboard = new Keyboard8042(cpu, pic, pit);
var biosKeyboardHandler = new BiosKeyboardHandler(cpu, bus);

using var display = new EmulatorDisplay(cpu, bus, video);
var dosEnv = new DosEnvironment(cpu, display.WriteOutputChar, video);

// ── POST Diagnostic Ports ───────────────────────────────────────────────────
bus.RegisterIoWrite(0x80, v => display.RecordPostCode(v));
bus.RegisterIoWrite(0x84, v => display.RecordPostCode(v)); // Fallback POST port

ProgramLoader.LoadRomFile(cpu, "./Roms/GLABIOS_0.4.2_8T.ROM");

display.Initialize();

// ── CPU Async Execution Loop ────────────────────────────────────────────────
// onTick        : pre-instruction hook (interrupt polling)
// onInstruction : post-instruction hook with exact executed cycle count
// onStep        : executed every 512 instructions for UI/display recording.

var cpuThread = cpu.StartAsync(
    onTick: () =>
    {
        if (cpu.Registers.HasFlag(CpuFlags.Interrupt) && pic.HasPendingInterrupt)
        {
            byte? vector = pic.Acknowledge();
            if (vector is not null)
                cpu.RequestInterrupt(vector.Value);
        }
    },
    onInstruction: cycles => pit.Step(cycles),
    onStep: () =>
    {
        if (traceIvt08)
        {
            ushort off = bus.ReadWord(0x20);
            ushort seg = bus.ReadWord(0x22);
            if (off != lastIvt08Offset || seg != lastIvt08Segment)
            {
                lastIvt08Offset = off;
                lastIvt08Segment = seg;
                global::System.Console.WriteLine($"IVT[08] update -> {seg:X4}:{off:X4}");
            }
        }

        display.OnStep();
    },
    stepInterval: 512,
    shouldStop: () => display.ShouldQuit,
    targetCyclesPerSecond: 4_770_000,
    cyclesPerInstruction: 4);

display.Run(keyboard); // Blocks on the main thread until the window is closed
cpuThread.Join(500);
