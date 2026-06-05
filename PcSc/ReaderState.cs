using System.Runtime.InteropServices;

namespace ScannerReady.Pcsc;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct ReaderState
{
    [MarshalAs(UnmanagedType.LPWStr)]
    public string Reader;

    public nint UserData;
    public uint CurrentState;
    public uint EventState;
    public uint AtrLength;

    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 36)]
    public byte[] Atr;

    public static ReaderState Create(string readerName, uint currentState)
    {
        return new ReaderState
        {
            Reader = readerName,
            UserData = nint.Zero,
            CurrentState = currentState,
            EventState = 0,
            AtrLength = 0,
            Atr = new byte[36]
        };
    }
}