namespace Emulator.System._8088;

public static class Alu
{
    public static byte Add8(Registers regs, byte dest, byte src, bool carryIn = false)
    {
        int cIn = carryIn && regs.HasFlag(CpuFlags.Carry) ? 1 : 0;
        int result = dest + src + cIn;
        byte res8 = (byte)result;

        UpdateZeroSignParity8(regs, res8);
        regs.SetFlag(CpuFlags.Carry, result > 0xFF);
        regs.SetFlag(CpuFlags.Overflow, (((dest ^ src ^ 0x80) & (res8 ^ dest)) & 0x80) != 0);
        regs.SetFlag(CpuFlags.Auxiliary, (((dest & 0x0F) + (src & 0x0F) + cIn) & 0x10) != 0);

        return res8;
    }

    public static ushort Add16(Registers regs, ushort dest, ushort src, bool carryIn = false)
    {
        int cIn = carryIn && regs.HasFlag(CpuFlags.Carry) ? 1 : 0;
        int result = dest + src + cIn;
        ushort res16 = (ushort)result;

        UpdateZeroSignParity16(regs, res16);
        regs.SetFlag(CpuFlags.Carry, result > 0xFFFF);
        regs.SetFlag(CpuFlags.Overflow, (((dest ^ src ^ 0x8000) & (res16 ^ dest)) & 0x8000) != 0);
        regs.SetFlag(CpuFlags.Auxiliary, (((dest & 0x0F) + (src & 0x0F) + cIn) & 0x10) != 0);

        return res16;
    }

    public static byte Sub8(Registers regs, byte dest, byte src, bool borrowIn = false)
    {
        int bIn = borrowIn && regs.HasFlag(CpuFlags.Carry) ? 1 : 0;
        int result = dest - src - bIn;
        byte res8 = (byte)result;

        UpdateZeroSignParity8(regs, res8);
        regs.SetFlag(CpuFlags.Carry, result < 0);
        regs.SetFlag(CpuFlags.Overflow, (((dest ^ src) & (dest ^ res8)) & 0x80) != 0);
        regs.SetFlag(CpuFlags.Auxiliary, (((dest & 0x0F) - (src & 0x0F) - bIn) & 0x10) != 0);

        return res8;
    }

    public static ushort Sub16(Registers regs, ushort dest, ushort src, bool borrowIn = false)
    {
        int bIn = borrowIn && regs.HasFlag(CpuFlags.Carry) ? 1 : 0;
        int result = dest - src - bIn;
        ushort res16 = (ushort)result;

        UpdateZeroSignParity16(regs, res16);
        regs.SetFlag(CpuFlags.Carry, result < 0);
        regs.SetFlag(CpuFlags.Overflow, (((dest ^ src) & (dest ^ res16)) & 0x8000) != 0);
        regs.SetFlag(CpuFlags.Auxiliary, (((dest & 0x0F) - (src & 0x0F) - bIn) & 0x10) != 0);

        return res16;
    }

    public static byte And8(Registers regs, byte dest, byte src)
    {
        byte res = (byte)(dest & src);
        UpdateZeroSignParity8(regs, res);
        regs.SetFlag(CpuFlags.Carry, false);
        regs.SetFlag(CpuFlags.Overflow, false);
        return res;
    }

    public static ushort And16(Registers regs, ushort dest, ushort src)
    {
        ushort res = (ushort)(dest & src);
        UpdateZeroSignParity16(regs, res);
        regs.SetFlag(CpuFlags.Carry, false);
        regs.SetFlag(CpuFlags.Overflow, false);
        return res;
    }

    public static byte Or8(Registers regs, byte dest, byte src)
    {
        byte res = (byte)(dest | src);
        UpdateZeroSignParity8(regs, res);
        regs.SetFlag(CpuFlags.Carry, false);
        regs.SetFlag(CpuFlags.Overflow, false);
        return res;
    }

    public static ushort Or16(Registers regs, ushort dest, ushort src)
    {
        ushort res = (ushort)(dest | src);
        UpdateZeroSignParity16(regs, res);
        regs.SetFlag(CpuFlags.Carry, false);
        regs.SetFlag(CpuFlags.Overflow, false);
        return res;
    }

    public static byte Xor8(Registers regs, byte dest, byte src)
    {
        byte res = (byte)(dest ^ src);
        UpdateZeroSignParity8(regs, res);
        regs.SetFlag(CpuFlags.Carry, false);
        regs.SetFlag(CpuFlags.Overflow, false);
        return res;
    }

    public static ushort Xor16(Registers regs, ushort dest, ushort src)
    {
        ushort res = (ushort)(dest ^ src);
        UpdateZeroSignParity16(regs, res);
        regs.SetFlag(CpuFlags.Carry, false);
        regs.SetFlag(CpuFlags.Overflow, false);
        return res;
    }

    public static byte ShiftLeft8(Registers regs, byte val, int count)
    {
        if (count == 0) return val;
        byte res = val;
        for (int i = 0; i < count; i++)
        {
            regs.SetFlag(CpuFlags.Carry, (res & 0x80) != 0);
            res = (byte)(res << 1);
        }
        UpdateZeroSignParity8(regs, res);
        if (count == 1)
            regs.SetFlag(CpuFlags.Overflow, ((res ^ (regs.HasFlag(CpuFlags.Carry) ? 0x80 : 0x00)) & 0x80) != 0);
        return res;
    }

    public static ushort ShiftLeft16(Registers regs, ushort val, int count)
    {
        if (count == 0) return val;
        ushort res = val;
        for (int i = 0; i < count; i++)
        {
            regs.SetFlag(CpuFlags.Carry, (res & 0x8000) != 0);
            res = (ushort)(res << 1);
        }
        UpdateZeroSignParity16(regs, res);
        if (count == 1)
            regs.SetFlag(CpuFlags.Overflow, ((res ^ (regs.HasFlag(CpuFlags.Carry) ? 0x8000 : 0x00)) & 0x8000) != 0);
        return res;
    }

    public static byte ShiftRight8(Registers regs, byte val, int count)
    {
        if (count == 0) return val;
        byte res = val;
        for (int i = 0; i < count; i++)
        {
            regs.SetFlag(CpuFlags.Carry, (res & 0x01) != 0);
            res = (byte)(res >> 1);
        }
        UpdateZeroSignParity8(regs, res);
        if (count == 1) regs.SetFlag(CpuFlags.Overflow, (val & 0x80) != 0);
        return res;
    }

    public static ushort ShiftRight16(Registers regs, ushort val, int count)
    {
        if (count == 0) return val;
        ushort res = val;
        for (int i = 0; i < count; i++)
        {
            regs.SetFlag(CpuFlags.Carry, (res & 0x01) != 0);
            res = (ushort)(res >> 1);
        }
        UpdateZeroSignParity16(regs, res);
        if (count == 1) regs.SetFlag(CpuFlags.Overflow, (val & 0x8000) != 0);
        return res;
    }

    public static void UpdateZeroSignParity8(Registers regs, byte val)
    {
        regs.SetFlag(CpuFlags.Zero, val == 0);
        regs.SetFlag(CpuFlags.Sign, (val & 0x80) != 0);
        regs.SetFlag(CpuFlags.Parity, (Helpers.PopCount(val) % 2) == 0);
    }

    public static void UpdateZeroSignParity16(Registers regs, ushort val)
    {
        regs.SetFlag(CpuFlags.Zero, val == 0);
        regs.SetFlag(CpuFlags.Sign, (val & 0x8000) != 0);
        byte low = (byte)(val & 0xFF);
        regs.SetFlag(CpuFlags.Parity, (Helpers.PopCount(low) % 2) == 0);
    }
}
