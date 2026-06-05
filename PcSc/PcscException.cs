namespace ScannerReady.Pcsc;

public sealed class PcscException : Exception
{
    public PcscException(string message, int errorCode) : base(message)
    {
        ErrorCode = errorCode;
    }

    public int ErrorCode { get; }
}