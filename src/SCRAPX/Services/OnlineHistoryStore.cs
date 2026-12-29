using System.IO;
using System.Text.Json;
using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Локальная история онлайна серверов. Steam не хранит историю, поэтому приложение записывает онлайн при каждой
/// успешной загрузке списка (то есть только когда ты открыл вкладку или нажал REFRESH, без фонового опроса).
/// </summary>
public interface IOnlineHistoryStore
{
    void Record(IEnumerable<ServerInfo> servers, DateTimeOffset now);

    /// <summary>Значения онлайна от старых к новым (пусто, если замеров нет).</summary>
    IReadOnlyList<int> Get(string key);
}

public sealed class OnlineHistoryStore : IOnlineHistoryStore
{
    public const int MaxSamplesPerServer = 200;
    public const int MaxServers = 1500;
    public static readonly TimeSpan MinInterval = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    private readonly string _path;
    // ключ сервера → плоский список [время, онлайн, время, онлайн, ...] (время в Unix-секундах)
    private readonly Dictionary<string, List<long>> _data = new();

    public OnlineHistoryStore(string path)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        try
        {
            if (File.Exists(_path) && JsonSerializer.Deserialize<Dictionary<string, List<long>>>(File.ReadAllText(_path)) is { } d)
            {
                foreach ((string k, List<long> v) in d)
                {
                    if (!string.IsNullOrEmpty(k) && v is { Count: > 0 } && v.Count % 2 == 0)
                        _data[k] = v;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _data.Clear();
        }
    }

    public static string KeyOf(ServerInfo s) => s.Address.Length > 0 ? s.Address : s.Id;

    public void Record(IEnumerable<ServerInfo> servers, DateTimeOffset now)
    {
        long t = now.ToUnixTimeSeconds();
        long oldest = (now - MaxAge).ToUnixTimeSeconds();
        bool changed = false;

        foreach (ServerInfo s in servers.OrderByDescending(x => x.Players).Take(MaxServers))
        {
            string key = KeyOf(s);
            if (!_data.TryGetValue(key, out List<long>? list))
            {
                list = new List<long>();
                _data[key] = list;
            }
            if (list.Count >= 2 && t - list[^2] < (long)MinInterval.TotalSeconds)
                continue;
            list.Add(t);
            list.Add(s.Players);
            while (list.Count > MaxSamplesPerServer * 2 || (list.Count >= 2 && list[0] < oldest))
                list.RemoveRange(0, 2);
            changed = true;
        }

        if (changed)
            Save();
    }

    public IReadOnlyList<int> Get(string key)
    {
        if (!_data.TryGetValue(key, out List<long>? list))
            return Array.Empty<int>();
        var values = new List<int>(list.Count / 2);
        for (int i = 1; i < list.Count; i += 2)
            values.Add((int)Math.Clamp(list[i], 0, int.MaxValue));
        return values;
    }

    private void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_data));
            File.Move(tmp, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // История необязательна: если записать нельзя, она живёт до закрытия программы.
        }
    }
}
