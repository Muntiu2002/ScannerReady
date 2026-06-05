namespace ScannerReady.Sessions;

public sealed record ScanResult(
    string UidHex,
    string UidDecimal,
    DateTimeOffset ScannedAt
);