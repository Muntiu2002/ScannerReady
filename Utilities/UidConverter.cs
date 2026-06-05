using System.Globalization;
using System.Numerics;

namespace ScannerReady.Utilities;

public static class UidConverter
{
    public static string ToHex(byte[] bytes)
    {
        return BitConverter.ToString(bytes).Replace("-", "");
    }

    public static string HexToDecimalString(string hex)
    {
        var value = BigInteger.Zero;

        foreach (var c in hex)
        {
            value *= 16;
            value += int.Parse(c.ToString(), NumberStyles.HexNumber);
        }

        return value.ToString();
    }
}