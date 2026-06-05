using System.Text;
using ScannerReady.Pcsc;
using ScannerReady.Server;
using ScannerReady.Sessions;
using ScannerReady.Utilities;

Console.OutputEncoding = Encoding.UTF8;

const string ServerUrl = "http://localhost:5055/";

try
{
    using var pcsc = new PcscContext();

    var readers = pcsc.ListReaders();
    if (readers.Count == 0)
    {
        Console.WriteLine("Reader not connected.");
        return;
    }

    var readerName = readers.FirstOrDefault(r =>
        r.Contains("ACR1252", StringComparison.OrdinalIgnoreCase)) ?? readers[0];

    var scanSession = new ScanSession();

    Console.WriteLine($"Reader connected: {readerName}");
    Console.WriteLine("Ready to use in web.");

    _ = Task.Run(() =>
    {
        pcsc.WatchCards(readerName, uid =>
        {
            var uidHex = UidConverter.ToHex(uid);
            var uidDecimal = UidConverter.HexToDecimalString(uidHex);

            if (scanSession.TryComplete(uidHex, uidDecimal))
            {
                Console.WriteLine($"Reader scanned and stored transaction value {uidDecimal}");
            }
        });
    });

    using var server = new ScannerHttpServer(ServerUrl, scanSession);
    await server.StartAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Reader backend error: {ex.Message}");
}