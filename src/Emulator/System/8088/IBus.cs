namespace Emulator.System._8088;

public interface IBus
{
    byte ReadByte(uint physicalAddress);
    void WriteByte(uint physicalAddress, byte value);

    ushort ReadWord(uint physicalAddress);
    void WriteWord(uint physicalAddress, ushort value);

    byte InPort(ushort port);
    void OutPort(ushort port, byte value);

    void RegisterIoRead(ushort port, Func<byte> hook);
    void RegisterIoWrite(ushort port, Action<byte> hook);
}
