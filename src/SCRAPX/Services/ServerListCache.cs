using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Кэш последнего списка серверов на диске (%APPDATA%\SCRAPX\servers_cache.json).
/// Нужен, чтобы вкладка открывалась мгновенно и не тратила лимит запросов. Повреждённый файл просто игнорируется.
/// </summary>
public sealed class ServerListCache
{
    private const int FormatVersion = 1;
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false,
    };

    private readonly string _path;

    public ServerListCache(string path)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
    }

    private sealed record Payload(int Version, DateTimeOffset SavedAt, List<ServerInfo> Servers);

    public ServerListResult? Load()
    {
        try
        {
            if (!File.Exists(_path))
                return null;
            Payload? p = JsonSerializer.Deserialize<Payload>(File.ReadAllText(_path), Options);
            if (p is null || p.Version != FormatVersion || p.Servers is null)
                return null;
            return new ServerListResult(p.Servers, p.SavedAt, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    public void Save(IReadOnlyList<ServerInfo> servers, DateTimeOffset time)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(new Payload(FormatVersion, time, servers.ToList()), Options));
            File.Move(tmp, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Кэш необязателен: если записать нельзя, работаем без него.
        }
    }
}

/// <summary>
/// Оборачивает реальный источник кэшем. Свежий кэш (моложе <see cref="MaxAge"/>) отдаётся без запроса в сеть.
/// Кэшируется только обычный запрос «популярные серверы»; поиск, границы онлайна и избранное всегда идут в сеть.
/// </summary>
public sealed class CachingServerListProvider : IServerListProvider
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(10);

    private readonly IServerListProvider _inner;
    private readonly ServerListCache _cache;
    private readonly TimeProvider _time;

    public CachingServerListProvider(IServerListProvider inner, ServerListCache cache, TimeProvider? time = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _time = time ?? TimeProvider.System;
    }

    public string SourceName => _inner.SourceName;

    public bool IsLive => _inner.IsLive;

    public bool HistoryCoversWeek => _inner.HistoryCoversWeek;

    public async Task<ServerListResult> GetServersAsync(ServerQuery query, CancellationToken cancellationToken)
    {
        if (query.IsDefault && !query.ForceRefresh)
        {
            ServerListResult? cached = _cache.Load();
            if (cached is not null && cached.Servers.Count > 0 && _time.GetUtcNow() - cached.LoadedAt < MaxAge && cached.LoadedAt <= _time.GetUtcNow().AddMinutes(1))
                return cached;
        }

        ServerListResult fresh = await _inner.GetServersAsync(query, cancellationToken).ConfigureAwait(false);
        if (query.IsDefault && fresh.Servers.Count > 0)
            _cache.Save(fresh.Servers, fresh.LoadedAt);
        return fresh;
    }

    public Task<IReadOnlyList<int>> GetOnlineHistoryAsync(ServerInfo server, CancellationToken cancellationToken)
        => _inner.GetOnlineHistoryAsync(server, cancellationToken);
}
