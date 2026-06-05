using System.Net;
using System.Text;
using System.Text.Json;
using ScannerReady.Sessions;

namespace ScannerReady.Server;

public sealed class ScannerHttpServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly ScanSession _scanSession;

    public ScannerHttpServer(string url, ScanSession scanSession)
    {
        _scanSession = scanSession;
        _listener.Prefixes.Add(url);
    }

    public async Task StartAsync()
    {
        _listener.Start();

        while (_listener.IsListening)
        {
            var context = await _listener.GetContextAsync();
            _ = Task.Run(() => HandleRequestAsync(context));
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext context)
    {
        AddCorsHeaders(context.Response);

        if (context.Request.HttpMethod == "OPTIONS")
        {
            context.Response.StatusCode = 204;
            context.Response.Close();
            return;
        }

        var path = context.Request.Url?.AbsolutePath;

        if (path == "/scan/start" && context.Request.HttpMethod == "POST")
        {
            var id = _scanSession.Start();

            Console.WriteLine($"Reader received message from web. Transaction started: {id}");

            await WriteJsonAsync(context.Response, 200, new
            {
                transactionId = id
            });

            return;
        }

        if (path == "/scan/status" && context.Request.HttpMethod == "GET")
        {
            var idText = context.Request.QueryString["id"];

            if (!Guid.TryParse(idText, out var id))
            {
                await WriteJsonAsync(context.Response, 400, new
                {
                    error = "Invalid transaction id"
                });

                return;
            }

            var status = _scanSession.GetStatus(id);

            if (status.State == "pending")
            {
                context.Response.StatusCode = 202;
                context.Response.Close();
                return;
            }

            if (status.State == "expired")
            {
                await WriteJsonAsync(context.Response, 410, new
                {
                    error = "Scan transaction expired"
                });

                return;
            }

            if (status.State == "missing")
            {
                await WriteJsonAsync(context.Response, 404, new
                {
                    error = "Scan transaction not found"
                });

                return;
            }

            Console.WriteLine($"Reader received message from web and returned {status.Result!.UidDecimal}");

            await WriteJsonAsync(context.Response, 200, new
            {
                uidHex = status.Result.UidHex,
                uidDecimal = status.Result.UidDecimal,
                scannedAt = status.Result.ScannedAt
            });

            return;
        }

        if (path == "/scan/cancel" && context.Request.HttpMethod == "POST")
        {
            var idText = context.Request.QueryString["id"];

            if (Guid.TryParse(idText, out var id))
                _scanSession.Cancel(id);

            context.Response.StatusCode = 204;
            context.Response.Close();
            return;
        }

        await WriteJsonAsync(context.Response, 404, new
        {
            error = "Endpoint not found"
        });
    }

    private static async Task WriteJsonAsync(HttpListenerResponse response, int statusCode, object data)
    {
        response.StatusCode = statusCode;
        response.ContentType = "application/json; charset=utf-8";

        var json = JsonSerializer.Serialize(data);
        var bytes = Encoding.UTF8.GetBytes(json);

        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes);
        response.Close();
    }

    private static void AddCorsHeaders(HttpListenerResponse response)
    {
        response.Headers.Add("Access-Control-Allow-Origin", "*");
        response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");
    }

    public void Dispose()
    {
        if (_listener.IsListening)
            _listener.Stop();

        _listener.Close();
    }
}