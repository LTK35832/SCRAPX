using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>Разобранные теги, которые Rust публикует в Steam (например: mp100,cp37,qp0,born1714136700,ts4,weekly,^o^z).</summary>
public sealed record SteamTags(
    int? MaxPlayers, int? Players, int? Queue, DateTimeOffset? Born, int? TeamSize,
    bool Weekly, bool Monthly, bool Vanilla, bool Modded, bool Pve, bool Official, string? RegionCode);

public static class SteamTagParser
{
    public static SteamTags Parse(string? gametype)
    {
        int? mp = null, cp = null, qp = null, ts = null;
        long? born = null;
        bool weekly = false, monthly = false, vanilla = false, modded = false, pve = false, official = false;
        string? region = null;

        foreach (string raw in (gametype ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string tag = raw.Length > 64 ? raw[..64] : raw;
            if (tag.StartsWith('^'))
            {
                // Сжатые флаги: ^w = weekly, ^v = vanilla, ^o = Oxide, ^z = Modded, ^y = Carbon.
                foreach (string part in tag.Split('^', StringSplitOptions.RemoveEmptyEntries))
                {
                    switch (part[0])
                    {
                        case 'w': weekly = true; break;
                        case 'v': vanilla = true; break;
                        case 'o': case 'z': case 'y': modded = true; break;
                    }
                }
                continue;
            }
            if (tag.StartsWith("$r", StringComparison.Ordinal) && tag.Length > 2)
            {
                region = tag[2..].ToLowerInvariant();
                continue;
            }
            if (TryNumber(tag, "mp", out long a)) { mp = (int)a; continue; }
            if (TryNumber(tag, "cp", out long b)) { cp = (int)b; continue; }
            if (TryNumber(tag, "qp", out long c)) { qp = (int)c; continue; }
            if (TryNumber(tag, "ts", out long d)) { ts = (int)d; continue; }
            if (TryNumber(tag, "born", out long e)) { born = e; continue; }

            switch (tag.ToLowerInvariant())
            {
                case "weekly": case "biweekly": weekly = true; break;
                case "monthly": monthly = true; break;
                case "vanilla": vanilla = true; break;
                case "modded": case "oxide": case "carbon": case "umod": modded = true; break;
                case "pve": pve = true; break;
                case "official": official = true; break;
            }
        }

        DateTimeOffset? bornTime = born is > 1_000_000_000 and < 4_000_000_000 ? DateTimeOffset.FromUnixTimeSeconds(born.Value) : null;
        return new SteamTags(mp, cp, qp, bornTime, ts, weekly, monthly, vanilla, modded, pve, official, region);
    }

    private static bool TryNumber(string tag, string prefix, out long value)
    {
        value = 0;
        if (!tag.StartsWith(prefix, StringComparison.Ordinal) || tag.Length == prefix.Length || tag.Length - prefix.Length > 12)
            return false;
        for (int i = prefix.Length; i < tag.Length; i++)
        {
            if (tag[i] is < '0' or > '9')
                return false;
        }
        return long.TryParse(tag.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}

/// <summary>
/// Список серверов Rust из Steam (IGameServersService/GetServerList, нужен бесплатный личный ключ Steam Web API).
/// Из тегов серверов берутся онлайн, слоты, дата вайпа (born), лимит группы (ts), тип (Oxide/Modded/vanilla), цикл вайпа (weekly/monthly).
/// Рейты и вайп BP в тегах не публикуются: они определяются по названию (приблизительно), а время следующего вайпа неизвестно.
/// </summary>
public sealed class SteamServerListProvider : IServerListProvider
{
    public const string Host = "api.steampowered.com";
    public const int RustAppId = 252490;
    public const int RequestLimit = 10000;
    public const int KeepServers = 3000;

    private static readonly System.Text.RegularExpressions.Regex RegionInTitle =
        new(@"\b(EU|NA|SA|ASIA|OCE|AU|US|RU)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    private readonly HttpClient _http;
    private readonly IServerSettings _settings;
    private readonly IOnlineHistoryStore? _history;
    private readonly TimeProvider _time;

    public SteamServerListProvider(HttpClient http, IServerSettings settings, IOnlineHistoryStore? history = null, TimeProvider? time = null)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _history = history;
        _time = time ?? TimeProvider.System;
    }

    public string SourceName => "STEAM";

    public bool IsLive => true;

    /// <summary>История строится из твоих загрузок списка и не покрывает ровную неделю.</summary>
    public bool HistoryCoversWeek => false;

    public static string BuildUrl(string key)
        => $"https://{Host}/IGameServersService/GetServerList/v1/?key={Uri.EscapeDataString(key)}&format=json&limit={RequestLimit}&filter="
           + Uri.EscapeDataString($"\\appid\\{RustAppId}");

    public async Task<ServerListResult> GetServersAsync(ServerQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string? key = _settings.SteamKey;
        if (!ServerSettingsValidation.IsValidSteamKey(key))
            throw new ServerSetupRequiredException();

        string json = await GetAsync(BuildUrl(key!), cancellationToken).ConfigureAwait(false);
        DateTimeOffset now = _time.GetUtcNow();
        IReadOnlyList<ServerInfo> all;
        try
        {
            all = ParseResponse(json);
        }
        catch (JsonException)
        {
            throw new ServerListException("UNEXPECTED ANSWER FROM STEAM");
        }

        _history?.Record(all, now);

        IEnumerable<ServerInfo> q = all;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string needle = query.Search.Trim();
            q = q.Where(s => s.Name.Contains(needle, StringComparison.OrdinalIgnoreCase));
        }
        if (query.MinPlayers > 0)
            q = q.Where(s => s.Players >= query.MinPlayers);
        if (query.MaxPlayers < 500)
            q = q.Where(s => s.Players <= query.MaxPlayers);
        return new ServerListResult(q.ToList(), now, false);
    }

    public Task<IReadOnlyList<int>> GetOnlineHistoryAsync(ServerInfo server, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(server);
        IReadOnlyList<int> h = _history?.Get(OnlineHistoryStore.KeyOf(server)) ?? Array.Empty<int>();
        if (h.Count < 2)
            throw new ServerListException("NOT ENOUGH HISTORY YET • IT IS BUILT FROM YOUR REFRESHES, COME BACK AFTER A FEW MORE");
        return Task.FromResult(h);
    }

    /// <summary>Разбор ответа Steam: серверы с игроками, по убыванию онлайна, не больше <see cref="KeepServers"/>.</summary>
    public static IReadOnlyList<ServerInfo> ParseResponse(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        var list = new List<ServerInfo>();
        if (doc.RootElement.ValueKind != JsonValueKind.Object
            || !doc.RootElement.TryGetProperty("response", out JsonElement resp) || resp.ValueKind != JsonValueKind.Object
            || !resp.TryGetProperty("servers", out JsonElement servers) || servers.ValueKind != JsonValueKind.Array)
            return list;

        foreach (JsonElement e in servers.EnumerateArray())
        {
            ServerInfo? s = ParseServer(e);
            if (s is not null && s.Players > 0)
                list.Add(s);
        }
        return list.OrderByDescending(s => s.Players).Take(KeepServers).ToList();
    }

    public static ServerInfo? ParseServer(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object)
            return null;
        string? addr = Str(e, "addr");
        string? ip = addr is null ? null : addr[..(addr.IndexOf(':') is var i and >= 0 ? i : addr.Length)];
        int gamePort = Int(e, "gameport");
        if (string.IsNullOrEmpty(ip) || !IPAddress.TryParse(ip, out _) || gamePort is < 1 or > 65535)
            return null;
        string address = $"{ip}:{gamePort}";

        string name = BattleMetricsParser.Clean(Str(e, "name"), 200) ?? address;
        SteamTags tags = SteamTagParser.Parse(Str(e, "gametype"));
        int players = Math.Max(0, tags.Players ?? Int(e, "players"));
        int max = Math.Max(tags.MaxPlayers ?? Int(e, "max_players"), players);

        DateTimeOffset lastWipe = tags.Born ?? BattleMetricsParser.UnknownWipe;
        WipeCycle cycle = tags.Weekly ? WipeCycle.Weekly : tags.Monthly ? WipeCycle.Monthly : BattleMetricsParser.DetectCycle(name, lastWipe, null);
        bool modded = tags.Modded || (!tags.Vanilla && BattleMetricsParser.DetectModded(null, false, false, name));

        return new ServerInfo(
            address, name, players, max, lastWipe,
            DetectRegion(tags.RegionCode, Int(e, "region"), name),
            BattleMetricsParser.DetectGroup(tags.TeamSize, name),
            modded,
            BattleMetricsParser.DetectRate(null, name),
            cycle,
            BattleMetricsParser.DetectBlueprintWipe(name, cycle),
            Array.Empty<int>(),
            address,
            null, null, null, BattleMetricsParser.Clean(Str(e, "map"), 80),
            tags.Pve || Regex.IsMatch(name, @"\bpve\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)),
            false, tags.Official);
    }

    public static ServerRegion DetectRegion(string? tagCode, int steamRegion, string title)
    {
        if (!string.IsNullOrEmpty(tagCode))
        {
            string c = tagCode;
            if (StartsWithAny(c, "us", "ca", "mx", "na")) return ServerRegion.NA;
            if (StartsWithAny(c, "br", "ar", "cl", "co", "pe", "sa")) return ServerRegion.SA;
            if (StartsWithAny(c, "au", "nz", "sg", "jp", "hk", "kr", "in", "cn", "tw", "th", "vn", "id", "ph", "my", "as", "oc")) return ServerRegion.Asia;
            return ServerRegion.EU;
        }
        try
        {
            Match m = RegionInTitle.Match(title);
            if (m.Success)
            {
                return m.Value.ToUpperInvariant() switch
                {
                    "NA" or "US" => ServerRegion.NA,
                    "SA" => ServerRegion.SA,
                    "ASIA" or "OCE" or "AU" => ServerRegion.Asia,
                    _ => ServerRegion.EU,
                };
            }
        }
        catch (RegexMatchTimeoutException) { }
        // Регионы Valve: 0-1 США, 2 Южная Америка, 3 Европа, 4-6 Азия/Океания/Ближний Восток, 7 Африка.
        return steamRegion switch { 0 or 1 => ServerRegion.NA, 2 => ServerRegion.SA, 4 or 5 or 6 => ServerRegion.Asia, _ => ServerRegion.EU };
    }

    private static bool StartsWithAny(string s, params string[] prefixes) => prefixes.Any(p => s.StartsWith(p, StringComparison.Ordinal));

    private static string? Str(JsonElement o, string name) => o.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int Int(JsonElement o, string name) => o.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : 0;

    private async Task<string> GetAsync(string url, CancellationToken ct)
    {
        try
        {
            using HttpResponseMessage r = await _http.GetAsync(url, ct).ConfigureAwait(false);
            if (r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new ServerAuthException("STEAM REJECTED THE KEY • CHECK IT IN SETTINGS (32 LETTERS AND DIGITS)");
            if (r.StatusCode == HttpStatusCode.TooManyRequests)
                throw new ServerListException("TOO MANY REQUESTS TO STEAM • WAIT A MINUTE AND TRY AGAIN");
            if (!r.IsSuccessStatusCode)
                throw new ServerListException($"STEAM ANSWERED WITH ERROR {(int)r.StatusCode}");
            return await r.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            throw new ServerListException("NO CONNECTION TO STEAM • CHECK YOUR INTERNET");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ServerListException("STEAM DID NOT ANSWER IN TIME");
        }
    }
}
