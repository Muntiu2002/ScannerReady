namespace ScannerReady.Sessions;

public sealed class ScanSession
{
    private readonly object _lock = new();

    private Guid? _activeId;
    private ScanResult? _result;
    private DateTimeOffset? _startedAt;

    public Guid Start()
    {
        lock (_lock)
        {
            _activeId = Guid.NewGuid();
            _result = null;
            _startedAt = DateTimeOffset.Now;

            return _activeId.Value;
        }
    }

    public bool TryComplete(string uidHex, string uidDecimal)
    {
        lock (_lock)
        {
            if (_activeId == null || _result != null || IsExpiredUnsafe())
                return false;

            _result = new ScanResult(uidHex, uidDecimal, DateTimeOffset.Now);
            return true;
        }
    }

    public ScanStatus GetStatus(Guid id)
    {
        lock (_lock)
        {
            if (_activeId == null || _activeId.Value != id)
                return new ScanStatus("missing", null);

            if (IsExpiredUnsafe())
            {
                ClearUnsafe();
                return new ScanStatus("expired", null);
            }

            if (_result == null)
                return new ScanStatus("pending", null);

            var result = _result;
            ClearUnsafe();

            return new ScanStatus("completed", result);
        }
    }

    public void Cancel(Guid id)
    {
        lock (_lock)
        {
            if (_activeId == id)
                ClearUnsafe();
        }
    }

    private bool IsExpiredUnsafe()
    {
        return _startedAt != null &&
               DateTimeOffset.Now - _startedAt.Value > TimeSpan.FromSeconds(30);
    }

    private void ClearUnsafe()
    {
        _activeId = null;
        _result = null;
        _startedAt = null;
    }
}