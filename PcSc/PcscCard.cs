using System.Runtime.InteropServices;

namespace ScannerReady.Pcsc;

public sealed class PcscCard : IDisposable
{
    private readonly nint _card;
    private readonly uint _activeProtocol;

    public PcscCard(nint card, uint activeProtocol)
    {
        _card = card;
        _activeProtocol = activeProtocol;
    }

    public byte[]? GetUid()
    {
        var response = Transmit(new byte[] { 0xFF, 0xCA, 0x00, 0x00, 0x00 });

        if (!IsSuccess(response))
            return null;

        return response[..^2];
    }

    private byte[] Transmit(byte[] command)
    {
        var sendPci = new ScardIoRequest
        {
            Protocol = _activeProtocol,
            PciLength = (uint)Marshal.SizeOf<ScardIoRequest>()
        };

        var receivePci = new ScardIoRequest
        {
            Protocol = _activeProtocol,
            PciLength = (uint)Marshal.SizeOf<ScardIoRequest>()
        };

        var receiveBuffer = new byte[258];
        var receiveLength = receiveBuffer.Length;

        PcscContext.Check(
            SCardTransmit(
                _card,
                ref sendPci,
                command,
                command.Length,
                ref receivePci,
                receiveBuffer,
                ref receiveLength
            ),
            "Cannot transmit APDU to card"
        );

        return receiveBuffer[..receiveLength];
    }

    private static bool IsSuccess(byte[] response)
    {
        return response.Length >= 2 &&
               response[^2] == 0x90 &&
               response[^1] == 0x00;
    }

    public void Dispose()
    {
        const uint SCARD_LEAVE_CARD = 0;

        if (_card != nint.Zero)
            SCardDisconnect(_card, SCARD_LEAVE_CARD);
    }

    [DllImport("winscard.dll")]
    private static extern int SCardTransmit(
        nint hCard,
        ref ScardIoRequest pioSendPci,
        byte[] pbSendBuffer,
        int cbSendLength,
        ref ScardIoRequest pioRecvPci,
        byte[] pbRecvBuffer,
        ref int pcbRecvLength
    );

    [DllImport("winscard.dll")]
    private static extern int SCardDisconnect(nint hCard, uint dwDisposition);
}