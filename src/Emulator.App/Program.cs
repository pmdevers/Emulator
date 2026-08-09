using Emulator.Display;
using Emulator.Environment;
using Emulator.System._8088;

var bus = new Bus();
var cpu = new CPU(bus);
var video = new VideoState();
var pic = new Pic8259(bus);
var pit = new Pit8253(bus, pic);

// Keyboard8042 automatically registers Port 0x60, 0x61, and 0x64 on bus
var keyboard = new Keyboard8042(cpu, pic, pit);
var biosKeyboardHandler = new BiosKeyboardHandler(cpu, bus);

using var display = new EmulatorDisplay(cpu, bus, video);
var dosEnv = new DosEnvironment(cpu, display.WriteOutputChar, video);

// ── POST Diagnostic Ports ───────────────────────────────────────────────────
bus.RegisterIoWrite(0x80, v => display.RecordPostCode(v));
bus.RegisterIoWrite(0x84, v => display.RecordPostCode(v)); // Fallback POST port

ProgramLoader.LoadRomFile(cpu, "./Roms/GLABIOS_0.4.2_8T.ROM");

// 🚀 NOP out all three GLaBIOS delay loops
bus.WriteByte(0xFE87E, 0x90); bus.WriteByte(0xFE87F, 0x90); // Loop 1
bus.WriteByte(0xFE894, 0x90); bus.WriteByte(0xFE895, 0x90); // Loop 2
bus.WriteByte(0xFE89D, 0x90); bus.WriteByte(0xFE89E, 0x90); // Loop 3
display.Initialize();

// ── CPU Async Execution Loop ────────────────────────────────────────────────
// onTick : Executed after EVERY instruction boundary.
// onStep : Executed every 512 instructions for UI/display recording.
var cpuThread = cpu.StartAsync(
    onTick: () =>
    {
        // 1. Advance PIT with a fixed baseline cycle budget per executed instruction.
        //    (Current CPU model increments CycleCount per instruction, not true 8088 timings.)
        pit.Step(4);

        // 2. Poll and deliver hardware interrupts immediately when IF = 1
        if (cpu.Registers.HasFlag(CpuFlags.Interrupt) && pic.HasPendingInterrupt)
        {
            byte? vector = pic.Acknowledge();
            if (vector.HasValue)
            {
                cpu.RequestInterrupt(vector.Value);
            }
        }
    },
    onStep: () =>
    {
        display.OnStep();
    },
    stepInterval: 512,
    shouldStop: () => display.ShouldQuit);

display.Run(keyboard); // Blocks on the main thread until the window is closed
cpuThread.Join(500);
