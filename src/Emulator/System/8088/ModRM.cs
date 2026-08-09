namespace Emulator.System._8088;

public readonly struct ModRM(byte raw)
{
    public byte Mod { get; } = (byte)((raw >> 6) & 0x03);
    public byte Reg { get; } = (byte)((raw >> 3) & 0x07);
    public byte RM { get; } = (byte)(raw & 0x07);
}
