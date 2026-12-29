using System.Globalization;
using System.Net;
using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Список серверов Rust из API BattleMetrics. С июля 2026 API платный: нужен токен подписки.
/// Приложение делает запросы только при открытии вкладки и по кнопке REFRESH или графика.
/// Загружаются самые популярные серверы (по онлайну), до <see cref="MaxPages"/> страниц по 100.
/// </summary>
public sealed class BattleMetricsServerListProvider : IServerListProvider
{
    public const int PageSize = 100;
    public const int MaxPages = 5;
    public const string ApiHost = "api.battlemetrics.com";

    private readonly HttpClient _http;
    private readonly TimeProvider _time;

    private readonly Func<string?>? _tokenProvider;

    public BattleMetricsServerListProvider(HttpClient http, TimeProvider? time = null, Func<string?>? tokenProvider = null)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _time = time ?? TimeProvider.System;
        _tokenProvider = tokenProvider;
    }

    public string SourceName => "BATTLEMETRICS";

    public bool IsLive => true;

    public bool HistoryCoversWeek => true;

    public static string BuildFirstUrl(ServerQuery query)
    {
        string url = $"https://{ApiHost}/servers?filter[game]=rust&filter[status]=online&sort=-players&page[size]={PageSize}";
        if (!string.IsNullOrWhiteSpace(query.Search))
            url += "&filter[search]=" + Uri.EscapeDataString(query.Search.Trim());
        if (query.MinPlayers > 0)
            url += "&filter[players][min]=" + query.MinPlayers.ToString(CultureInfo.InvariantCulture);
        if (query.MaxPlayers < 500)
            url += "&filter[players][max]=" + query.MaxPlayers.ToString(CultureInfo.InvariantCulture);
        string[] ids = (query.Ids ?? Array.Empty<string>()).Where(i => i.Length > 0 && i.All(char.IsDigit)).Take(PageSize).ToArray();
        if (ids.Length > 0)
            url += "&filter[ids][whitelist]=" + string.Join(",", ids);
        return url;
    }

    /// <summary>Ссылку на следующую страницу принимаем только с хоста BattleMetrics по https.</summary>
    public static bool IsAllowedUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out Uri? u) && u.Scheme == Uri.UriSchemeHttps && u.Host.Equals(ApiHost, StringComparison.OrdinalIgnoreCase);

    public async Task<ServerListResult> GetServersAsync(ServerQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var result = new List<ServerInfo>();
        var seen = new HashSet<string>();
        string? url = BuildFirstUrl(query);
        for (int page = 0; page < MaxPages && url is not null; page++)
        {
            string json = await GetAsync(url, cancellationToken).ConfigureAwait(false);
            (IReadOnlyList<ServerInfo> servers, string? next) = ParseOrThrow(json);
            foreach (ServerInfo s in servers)
            {
                if (seen.Add(s.Id))
                    result.Add(s);
            }
            if (servers.Count == 0)
                break;
            url = IsAllowedUrl(next) ? next : null;
        }
        return new ServerListResult(result, _time.GetUtcNow(), false);
    }

    public async Task<IReadOnlyList<int>> GetOnlineHistoryAsync(ServerInfo server, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(server);
        if (server.Id.Length == 0 || !server.Id.All(char.IsDigit))
            throw new ServerListException("NO HISTORY FOR THIS SERVER");

        DateTimeOffset stop = _time.GetUtcNow();
        DateTimeOffset start = stop.AddDays(-7);
        string url = $"https://{ApiHost}/servers/{server.Id}/player-count-history?start={Iso(start)}&stop={Iso(stop)}&resolution=60";
        string json = await GetAsync(url, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<int> history;
        try
        {
            history = BattleMetricsParser.ParseHistory(json);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new ServerListException("UNEXPECTED ANSWER FROM BATTLEMETRICS");
        }
        if (history.Count < 2)
            throw new ServerListException("NOT ENOUGH HISTORY FOR THIS SERVER YET");
        return history;
    }

    private static string Iso(DateTimeOffset t) => t.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static (IReadOnlyList<ServerInfo>, string?) ParseOrThrow(string json)
    {
        try
        {
            return BattleMetricsParser.ParsePage(json);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new ServerListException("UNEXPECTED ANSWER FROM BATTLEMETRICS");
        }
    }

    private async Task<string> GetAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            string? token = _tokenProvider?.Invoke();
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            using HttpResponseMessage response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new ServerAuthException("BATTLEMETRICS REJECTED THE TOKEN • CHECK THE TOKEN AND THE SUBSCRIPTION");
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new ServerListException("TOO MANY REQUESTS TO BATTLEMETRICS • WAIT A MINUTE AND TRY AGAIN");
            if (!response.IsSuccessStatusCode)
                throw new ServerListException($"BATTLEMETRICS ANSWERED WITH ERROR {(int)response.StatusCode}");
            return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            throw new ServerListException("NO CONNECTION TO BATTLEMETRICS • CHECK YOUR INTERNET");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ServerListException("BATTLEMETRICS DID NOT ANSWER IN TIME");
        }
    }
}
