using Emulator.System._8088;
using Silk.NET.SDL;

namespace Emulator.App;

/// <summary>
/// Bridges SDL2 keyboard events to the 8042 keyboard controller.
/// Lives in the App layer so Core has no SDL dependency.
/// </summary>
public static class KeyboardSdlBridge
{
    /// <summary>
    /// Injects a key press from an SDL scancode as XT Set-1 make+break codes.
    /// </summary>
    public static void InjectSdlScancode(this Keyboard8042 keyboard, Scancode scancode)
    {
        byte makeCode = ToXtScanCode(scancode);
        if (makeCode == 0) return;
        keyboard.SendScanCode(makeCode);
        keyboard.SendScanCode((byte)(makeCode | 0x80));
    }

    private static byte ToXtScanCode(Scancode sc) => sc switch
    {
        Scancode.ScancodeEscape    => 0x01,
        Scancode.Scancode1         => 0x02,
        Scancode.Scancode2         => 0x03,
        Scancode.Scancode3         => 0x04,
        Scancode.Scancode4         => 0x05,
        Scancode.Scancode5         => 0x06,
        Scancode.Scancode6         => 0x07,
        Scancode.Scancode7         => 0x08,
        Scancode.Scancode8         => 0x09,
        Scancode.Scancode9         => 0x0A,
        Scancode.Scancode0         => 0x0B,
        Scancode.ScancodeBackspace => 0x0E,
        Scancode.ScancodeTab       => 0x0F,
        Scancode.ScancodeQ         => 0x10,
        Scancode.ScancodeW         => 0x11,
        Scancode.ScancodeE         => 0x12,
        Scancode.ScancodeR         => 0x13,
        Scancode.ScancodeT         => 0x14,
        Scancode.ScancodeY         => 0x15,
        Scancode.ScancodeU         => 0x16,
        Scancode.ScancodeI         => 0x17,
        Scancode.ScancodeO         => 0x18,
        Scancode.ScancodeP         => 0x19,
        Scancode.ScancodeReturn    => 0x1C,
        Scancode.ScancodeA         => 0x1E,
        Scancode.ScancodeS         => 0x1F,
        Scancode.ScancodeD         => 0x20,
        Scancode.ScancodeF         => 0x21,
        Scancode.ScancodeG         => 0x22,
        Scancode.ScancodeH         => 0x23,
        Scancode.ScancodeJ         => 0x24,
        Scancode.ScancodeK         => 0x25,
        Scancode.ScancodeL         => 0x26,
        Scancode.ScancodeZ         => 0x2C,
        Scancode.ScancodeX         => 0x2D,
        Scancode.ScancodeC         => 0x2E,
        Scancode.ScancodeV         => 0x2F,
        Scancode.ScancodeB         => 0x30,
        Scancode.ScancodeN         => 0x31,
        Scancode.ScancodeM         => 0x32,
        Scancode.ScancodeSpace     => 0x39,
        _ => 0x00
    };
}
