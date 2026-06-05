using ScannerReady.Utilities;

namespace ScannerReady.Tests;

public class UidConverterTests
{
    [Fact]
    public void ToHex_ShouldConvertBytesToHexString()
    {
        var bytes = new byte[] { 0x04, 0xAA, 0xBB, 0xCC };

        var result = UidConverter.ToHex(bytes);

        Assert.Equal("04AABBCC", result);
    }

    [Fact]
    public void HexToDecimalString_ShouldConvertHexToDecimal()
    {
        var result = UidConverter.HexToDecimalString("0A");

        Assert.Equal("10", result);
    }

    [Fact]
    public void HexToDecimalString_ShouldConvertLongHexToDecimal()
    {
        var result = UidConverter.HexToDecimalString("FF");

        Assert.Equal("255", result);
    }
}