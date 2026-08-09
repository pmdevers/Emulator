using Emulator;
using Emulator.Display;
using Emulator.Environment;
using Emulator.System._8088;

var bus = new Bus();
var cpu = new CPU(bus);
var keyboard = new Keyboard8042(cpu);
var biosKeyboardHandler = new BiosKeyboardHandler(cpu, bus);

using var display = new EmulatorDisplay(cpu, bus);
var dosEnv = new DosEnvironment(cpu, display.WriteOutputChar);

ProgramLoader.LoadComProgram(cpu, Programs.WelcomeProgram);

display.Initialize();

var cpuThread = cpu.StartAsync(onStep: display.OnStep, shouldStop: () => display.ShouldQuit);

display.Run(keyboard); // blocks on the main thread until window is closed

cpuThread.Join(500);
