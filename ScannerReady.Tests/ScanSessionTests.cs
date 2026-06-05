using ScannerReady.Sessions;

namespace ScannerReady.Tests;

public class ScanSessionTests
{
    [Fact]
    public void Start_ShouldReturnTransactionId()
    {
        var session = new ScanSession();

        var id = session.Start();

        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public void GetStatus_ShouldReturnPending_WhenSessionStartedAndNoScanCompleted()
    {
        var session = new ScanSession();
        var id = session.Start();

        var status = session.GetStatus(id);

        Assert.Equal("pending", status.State);
        Assert.Null(status.Result);
    }

    [Fact]
    public void TryComplete_ShouldReturnTrue_WhenSessionIsActive()
    {
        var session = new ScanSession();
        session.Start();

        var result = session.TryComplete("04AABBCC", "78396364");

        Assert.True(result);
    }

    [Fact]
    public void GetStatus_ShouldReturnCompleted_WhenScanWasCompleted()
    {
        var session = new ScanSession();
        var id = session.Start();

        session.TryComplete("04AABBCC", "78396364");

        var status = session.GetStatus(id);

        Assert.Equal("completed", status.State);
        Assert.NotNull(status.Result);
        Assert.Equal("04AABBCC", status.Result!.UidHex);
        Assert.Equal("78396364", status.Result.UidDecimal);
    }

    [Fact]
    public void GetStatus_ShouldReturnMissing_WhenTransactionIdIsWrong()
    {
        var session = new ScanSession();
        session.Start();

        var status = session.GetStatus(Guid.NewGuid());

        Assert.Equal("missing", status.State);
        Assert.Null(status.Result);
    }

    [Fact]
    public void Cancel_ShouldRemoveActiveSession()
    {
        var session = new ScanSession();
        var id = session.Start();

        session.Cancel(id);

        var status = session.GetStatus(id);

        Assert.Equal("missing", status.State);
    }
}