using System.Runtime.InteropServices;
using System.Text;

namespace ScannerReady.Pcsc;

public sealed class PcscContext : IDisposable
{
    private const uint SCARD_SCOPE_USER = 0;
    private const uint SCARD_SHARE_SHARED = 2;
    private const uint SCARD_PROTOCOL_T0 = 1;
    private const uint SCARD_PROTOCOL_T1 = 2;

    private const uint SCARD_STATE_UNAWARE = 0x0000;
    private const uint SCARD_STATE_CHANGED = 0x0002;
    private const uint SCARD_STATE_EMPTY = 0x0010;
    private const uint SCARD_STATE_PRESENT = 0x0020;

    private const int SCARD_E_TIMEOUT = unchecked((int)0x8010000A);

    private readonly nint _context;

    public PcscContext()
    {
        Check(
            SCardEstablishContext(SCARD_SCOPE_USER, nint.Zero, nint.Zero, out _context),
            "Cannot initialize PC/SC context"
        );
    }

    public List<string> ListReaders()
    {
        var length = 0;

        var result = SCardListReaders(_context, null, null, ref length);

        if (result != 0)
        {
            if ((uint)result == 0x8010002E)
                return new List<string>();

            throw new PcscException("Cannot list PC/SC readers", result);
        }

        var buffer = new StringBuilder(length);

        Check(
            SCardListReaders(_context, null, buffer, ref length),
            "Cannot read PC/SC readers"
        );

        return buffer
            .ToString()
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .ToList();
    }

    public void WatchCards(string readerName, Action<byte[]> onUidRead)
    {
        var states = new[]
        {
            ReaderState.Create(readerName, SCARD_STATE_UNAWARE)
        };

        while (true)
        {
            var result = SCardGetStatusChange(_context, 1000, states, 1);

            if (result == SCARD_E_TIMEOUT)
                continue;

            Check(result, "Cannot check reader state");

            var state = states[0];

            var changed = (state.EventState & SCARD_STATE_CHANGED) != 0;
            var present = (state.EventState & SCARD_STATE_PRESENT) != 0;
            var empty = (state.EventState & SCARD_STATE_EMPTY) != 0;

            states[0].CurrentState = state.EventState;

            if (!changed || empty)
                continue;

            if (present)
            {
                try
                {
                    using var card = Connect(readerName);
                    var uid = card.GetUid();

                    if (uid != null)
                        onUidRead(uid);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Reader scan error: {ex.Message}");
                }

                WaitUntilCardRemoved(states);
            }
        }
    }

    private void WaitUntilCardRemoved(ReaderState[] states)
    {
        while (true)
        {
            var result = SCardGetStatusChange(_context, 1000, states, 1);

            if (result == SCARD_E_TIMEOUT)
                continue;

            Check(result, "Cannot wait card removal");

            var state = states[0];
            states[0].CurrentState = state.EventState;

            var stillPresent = (state.EventState & SCARD_STATE_PRESENT) != 0;

            if (!stillPresent)
                return;
        }
    }

    private PcscCard Connect(string readerName)
    {
        Check(
            SCardConnect(
                _context,
                readerName,
                SCARD_SHARE_SHARED,
                SCARD_PROTOCOL_T0 | SCARD_PROTOCOL_T1,
                out var card,
                out var activeProtocol
            ),
            "Cannot connect to card"
        );

        return new PcscCard(card, activeProtocol);
    }

    internal static void Check(int result, string message)
    {
        if (result != 0)
            throw new PcscException(message, result);
    }

    public void Dispose()
    {
        if (_context != nint.Zero)
            SCardReleaseContext(_context);
    }

    [DllImport("winscard.dll")]
    private static extern int SCardEstablishContext(
        uint dwScope,
        nint pvReserved1,
        nint pvReserved2,
        out nint phContext
    );

    [DllImport("winscard.dll", CharSet = CharSet.Unicode)]
    private static extern int SCardListReaders(
        nint hContext,
        string? mszGroups,
        StringBuilder? mszReaders,
        ref int pcchReaders
    );

    [DllImport("winscard.dll", CharSet = CharSet.Unicode)]
    private static extern int SCardConnect(
        nint hContext,
        string szReader,
        uint dwShareMode,
        uint dwPreferredProtocols,
        out nint phCard,
        out uint pdwActiveProtocol
    );

    [DllImport("winscard.dll", EntryPoint = "SCardGetStatusChangeW", CharSet = CharSet.Unicode)]
    private static extern int SCardGetStatusChange(
        nint hContext,
        uint dwTimeout,
        [In, Out] ReaderState[] rgReaderStates,
        uint cReaders
    );

    [DllImport("winscard.dll")]
    private static extern int SCardReleaseContext(nint hContext);
}