using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Contracts.Dtos;

namespace AirQualityMonitor.Infrastructure.Http;
public sealed class EmbeddedHttpServer : IDisposable
{
    private readonly IMeasurementService _measurementService;
    private readonly ISystemLogService _logService;
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    public bool IsRunning { get; private set; }
    public int Port { get; private set; } = 5055;
    public string Prefix { get; private set; } = "http://0.0.0.0:5055/";

    public EmbeddedHttpServer(IMeasurementService measurementService, ISystemLogService logService)
    {
        _measurementService = measurementService;
        _logService = logService;
    }

    public void Start(string? prefix = null)
    {
        if (IsRunning) return;

        Port = ParsePort(prefix) ?? 5055;
        Prefix = $"http://0.0.0.0:{Port}/";

        _listener = new TcpListener(IPAddress.Any, Port);
        _listener.Start();
        _logService.Info("HTTP", $"TCP listener started on port {Port}.");

        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => ListenLoop(_cts.Token));
        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning) return;

        _cts?.Cancel();
        _listener?.Stop();
        IsRunning = false;
        _logService.Info("HTTP", "TCP listener stopped.");
    }

    private async Task ListenLoop(CancellationToken token)
    {
        if (_listener == null) return;

        while (!token.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(token);
                _ = Task.Run(() => HandleClient(client, token), token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                if (!IsRunning) break;
            }
        }
    }

    private async Task HandleClient(TcpClient client, CancellationToken token)
    {
        using var clientToDispose = client;

        try
        {
            client.ReceiveTimeout = 10000;
            client.SendTimeout = 10000;

            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);

            var requestLine = await reader.ReadLineAsync(token);
            if (string.IsNullOrWhiteSpace(requestLine))
            {
                await WriteJson(stream, 400, new MeasurementPostResultDto { Ok = false, Message = "Empty request." }, token);
                return;
            }

            var requestParts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (requestParts.Length < 2)
            {
                await WriteJson(stream, 400, new MeasurementPostResultDto { Ok = false, Message = "Invalid request line." }, token);
                return;
            }

            var method = requestParts[0].Trim().ToUpperInvariant();
            var path = requestParts[1].Trim();

            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string? line;
            while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync(token)))
            {
                var separatorIndex = line.IndexOf(':');
                if (separatorIndex > 0)
                {
                    var name = line[..separatorIndex].Trim();
                    var value = line[(separatorIndex + 1)..].Trim();
                    headers[name] = value;
                }
            }

            if (method == "GET" && path == "/api/health")
            {
                await WriteJson(stream, 200, new { ok = true, message = "AirQualityMonitor HTTP server is running.", port = Port }, token);
                return;
            }

            if (method != "POST" || path != "/api/device/measurement")
            {
                _logService.Warning("HTTP", $"Rejected request: {method} {path}.");
                await WriteJson(stream, 404, new MeasurementPostResultDto { Ok = false, Message = "Not found." }, token);
                return;
            }

            if (!headers.TryGetValue("Content-Length", out var lengthText) || !int.TryParse(lengthText, out var contentLength) || contentLength <= 0)
            {
                _logService.Warning("HTTP", "Rejected measurement request: missing or invalid Content-Length.");
                await WriteJson(stream, 400, new MeasurementPostResultDto { Ok = false, Message = "Missing or invalid Content-Length." }, token);
                return;
            }

            var buffer = new char[contentLength];
            var offset = 0;
            while (offset < contentLength)
            {
                var read = await reader.ReadAsync(buffer.AsMemory(offset, contentLength - offset), token);
                if (read == 0) break;
                offset += read;
            }

            var body = new string(buffer, 0, offset);
            var dto = JsonSerializer.Deserialize<MeasurementPostDto>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (dto == null)
            {
                _logService.Warning("HTTP", "Rejected measurement request: invalid JSON.");
                await WriteJson(stream, 400, new MeasurementPostResultDto { Ok = false, Message = "Invalid JSON." }, token);
                return;
            }

            var result = _measurementService.Ingest(dto);
            await WriteJson(stream, result.Ok ? 200 : 400, result, token);
        }
        catch (JsonException)
        {
            _logService.Warning("HTTP", "Rejected measurement request: invalid JSON.");
            try
            {
                using var stream = client.GetStream();
                await WriteJson(stream, 400, new MeasurementPostResultDto { Ok = false, Message = "Invalid JSON." }, token);
            }
            catch
            {
                // this is to ignore failed error writes
            }
        }
        catch (Exception ex)
        {
            _logService.Error("HTTP", ex.Message);
            try
            {
                using var stream = client.GetStream();
                await WriteJson(stream, 500, new MeasurementPostResultDto { Ok = false, Message = ex.Message }, token);
            }
            catch
            {
                // again
            }
        }
    }

    private static async Task WriteJson(Stream stream, int statusCode, object data, CancellationToken token)
    {
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        var bytes = Encoding.UTF8.GetBytes(json);
        var statusText = statusCode switch
        {
            200 => "OK",
            400 => "Bad Request",
            404 => "Not Found",
            500 => "Internal Server Error",
            _ => "OK"
        };

        var header =
            $"HTTP/1.1 {statusCode} {statusText}\r\n" +
            "Content-Type: application/json; charset=utf-8\r\n" +
            $"Content-Length: {bytes.Length}\r\n" +
            "Connection: close\r\n" +
            "Access-Control-Allow-Origin: *\r\n" +
            "\r\n";

        var headerBytes = Encoding.ASCII.GetBytes(header);
        await stream.WriteAsync(headerBytes, token);
        await stream.WriteAsync(bytes, token);
        await stream.FlushAsync(token);
    }

    private static int? ParsePort(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return null;
        if (Uri.TryCreate(prefix, UriKind.Absolute, out var uri) && uri.Port > 0) return uri.Port;
        return null;
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}
