using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Выбирает источник по настройкам. Если задан токен BattleMetrics, используется он (больше данных: график за 7 дней, следующий вайп).
/// Если токена нет или он отвергнут, используется Steam (бесплатный ключ). Если нет ничего: просим настроить источник.
/// </summary>
public sealed class SwitchingServerListProvider : IServerListProvider
{
    private readonly IServerSettings _settings;
    private readonly IServerListProvider _battleMetrics;
    private readonly IServerListProvider _steam;
    private IServerListProvider? _active;

    public SwitchingServerListProvider(IServerSettings settings, IServerListProvider battleMetrics, IServerListProvider steam)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _battleMetrics = battleMetrics ?? throw new ArgumentNullException(nameof(battleMetrics));
        _steam = steam ?? throw new ArgumentNullException(nameof(steam));
    }

    public string SourceName => _active?.SourceName
        ?? (ServerSettingsValidation.IsValidToken(_settings.BattleMetricsToken) ? _battleMetrics.SourceName
            : ServerSettingsValidation.IsValidSteamKey(_settings.SteamKey) ? _steam.SourceName : "NOT SET UP");

    public bool IsLive => true;

    public bool HistoryCoversWeek => (_active ?? (ServerSettingsValidation.IsValidToken(_settings.BattleMetricsToken) ? _battleMetrics : _steam)).HistoryCoversWeek;

    public async Task<ServerListResult> GetServersAsync(ServerQuery query, CancellationToken cancellationToken)
    {
        bool hasToken = ServerSettingsValidation.IsValidToken(_settings.BattleMetricsToken);
        bool hasKey = ServerSettingsValidation.IsValidSteamKey(_settings.SteamKey);
        string? notice = null;

        if (hasToken)
        {
            try
            {
                ServerListResult r = await _battleMetrics.GetServersAsync(query, cancellationToken).ConfigureAwait(false);
                _active = _battleMetrics;
                return r;
            }
            catch (ServerAuthException ex) when (hasKey)
            {
                notice = ex.Message + " • USING STEAM INSTEAD";
            }
        }

        if (hasKey)
        {
            ServerListResult r = await _steam.GetServersAsync(query, cancellationToken).ConfigureAwait(false);
            _active = _steam;
            return notice is null ? r : r with { Notice = notice };
        }

        _active = null;
        throw new ServerSetupRequiredException();
    }

    public Task<IReadOnlyList<int>> GetOnlineHistoryAsync(ServerInfo server, CancellationToken cancellationToken)
        => (_active ?? _steam).GetOnlineHistoryAsync(server, cancellationToken);
}
