using System.Net.WebSockets;
using System.Text.Json;

namespace SCRAPX.Services.Browser;

/// <summary>
/// Минимальный клиент Chrome DevTools Protocol поверх WebSocket (без сторонних библиотек).
/// Запросы отправляются по одному, события браузера игнорируются.
/// </summary>
internal sealed class CdpConnection : IDisposable
{
    private readonly ClientWebSocket _socket = new();
    private int _nextId;

    public Task ConnectAsync(Uri uri, CancellationToken ct) => _socket.ConnectAsync(uri, ct);

    public async Task<JsonElement> SendAsync(string method, object? parameters, CancellationToken ct)
    {
        int id = ++_nextId;
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new { id, method, @params = parameters ?? new { } });
        await _socket.SendAsync(payload, WebSocketMessageType.Text, true, ct).ConfigureAwait(false);

        while (true)
        {
            using JsonDocument doc = await ReceiveAsync(ct).ConfigureAwait(false);
            JsonElement root = doc.RootElement;
            if (!root.TryGetProperty("id", out JsonElement idElement) || idElement.GetInt32() != id)
                continue;
            if (root.TryGetProperty("error", out JsonElement error))
                throw new InvalidOperationException($"CDP {method} failed: {error}");
            return root.TryGetProperty("result", out JsonElement result) ? result.Clone() : default;
        }
    }

    private async Task<JsonDocument> ReceiveAsync(CancellationToken ct)
    {
        var buffer = new byte[16 * 1024];
        using var stream = new MemoryStream();
        while (true)
        {
            ValueWebSocketReceiveResult r = await _socket.ReceiveAsync(buffer.AsMemory(), ct).ConfigureAwait(false);
            if (r.MessageType == WebSocketMessageType.Close)
                throw new InvalidOperationException("The browser closed the debugging connection.");
            stream.Write(buffer, 0, r.Count);
            if (r.EndOfMessage)
                break;
        }
        stream.Position = 0;
        return await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
    }

    public void Dispose() => _socket.Dispose();
}
