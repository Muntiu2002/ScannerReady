using System.Runtime.InteropServices;

namespace ScannerReady.Pcsc;

[StructLayout(LayoutKind.Sequential)]
internal struct ScardIoRequest
{
    public uint Protocol;
    public uint PciLength;
}