namespace ScannerReady.Sessions;

public sealed record ScanStatus(
    string State,
    ScanResult? Result
);