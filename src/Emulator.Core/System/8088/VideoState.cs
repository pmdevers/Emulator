namespace Emulator.System._8088;

/// <summary>
/// Tracks the current video mode and provides the VGA-256 colour palette.
/// Video RAM for Mode 13h lives at physical address 0xA0000 (64 000 bytes).
/// </summary>
public class VideoState
{
    // ── Constants ─────────────────────────────────────────────────────────────
    public const int Mode13Width   = 320;
    public const int Mode13Height  = 200;
    public const uint VideoRamBase = 0xA0000;

    // ── State ─────────────────────────────────────────────────────────────────
    public byte CurrentMode { get; private set; } = 0x03; // text mode by default

    public bool IsGraphicsMode => CurrentMode == 0x13;

    public void SetMode(byte mode) => CurrentMode = mode;

    // ── Palette ───────────────────────────────────────────────────────────────
    // Standard VGA 256-colour palette (R, G, B per entry).
    // Values scaled to 0-255 from the 6-bit VGA DAC range (×4).
    public static readonly (byte R, byte G, byte B)[] Palette = BuildPalette();

    private static (byte R, byte G, byte B)[] BuildPalette()
    {
        var p = new (byte R, byte G, byte B)[256];

        // ── 0-15: Standard CGA/EGA colours ───────────────────────────────────
        (byte, byte, byte)[] cga =
        [
            (0,   0,   0  ), // 0  black
            (0,   0,   168 ), // 1  blue
            (0,   168, 0  ), // 2  green
            (0,   168, 168 ), // 3  cyan
            (168, 0,   0  ), // 4  red
            (168, 0,   168 ), // 5  magenta
            (168, 84,  0  ), // 6  brown
            (168, 168, 168 ), // 7  light grey
            (84,  84,  84 ), // 8  dark grey
            (84,  84,  255 ), // 9  bright blue
            (84,  255, 84 ), // 10 bright green
            (84,  255, 255 ), // 11 bright cyan
            (255, 84,  84 ), // 12 bright red
            (255, 84,  255 ), // 13 bright magenta
            (255, 255, 84 ), // 14 yellow
            (255, 255, 255 ), // 15 white
        ];
        for (int i = 0; i < 16; i++) p[i] = cga[i];

        // ── 16-231: 6×6×6 colour cube ────────────────────────────────────────
        int idx = 16;
        for (int r = 0; r < 6; r++)
        for (int g = 0; g < 6; g++)
        for (int b = 0; b < 6; b++)
        {
            p[idx++] = (
                (byte)(r == 0 ? 0 : 55 + r * 40),
                (byte)(g == 0 ? 0 : 55 + g * 40),
                (byte)(b == 0 ? 0 : 55 + b * 40)
            );
        }

        // ── 232-255: Greyscale ramp ───────────────────────────────────────────
        for (int i = 0; i < 24; i++)
        {
            byte v = (byte)(8 + i * 10);
            p[idx++] = (v, v, v);
        }

        return p;
    }
}
