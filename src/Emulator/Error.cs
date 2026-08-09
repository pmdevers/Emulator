namespace Emulator;

public static class Error
{
    public static NotImplementedException OpCodeNotImplemented(ushort opcode)
    {
        return new NotImplementedException($"Opcode {opcode:X2} not implemented.");
    }

    internal static Exception InterruptWasNotHandled()
    {
        return new InvalidOperationException("Interrupt was not handled.");
    }
}
