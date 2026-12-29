using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;
using SCRAPX.Services;

namespace SCRAPX.ViewModels;

public enum ServerSort { Players, LastWipe, Drop, Ping }

/// <summary>
/// Вкладка SERVERS: поиск и фильтры по списку серверов. Список запрашивается только при открытии и по кнопке REFRESH,
/// график онлайна по кнопке в строке. Фонового опроса нет. Подключение идёт через Steam (steam://connect/).
/// </summary>
public sealed class ServersViewModel : ObservableObject
{
    /// <summary>Сервер с онлайном меньше этого значения считается «мёртвым».</summary>
    public const int DeadThreshold = 5;

    public const int MaxPlayersLimit = 500;

    private readonly IServerListProvider _provider;
    private readonly INotificationService _notifications;
    private readonly TimeProvider _time;
    private readonly IServerConnector? _connector;
    private readonly IFavoritesStore? _favorites;
    private readonly IPingService? _ping;
    private readonly Dictionary<string, int?> _pings = new();
    private readonly ServerRowCallbacks _callbacks;
    private bool _onlyFavorites;
    private readonly Dictionary<string, IReadOnlyList<int>> _histories = new();
    private bool _isLoading;
    private string _statusText = "";
    private IReadOnlyList<ServerInfo> _all = Array.Empty<ServerInfo>();
    private IReadOnlyList<ServerRowViewModel> _visible = Array.Empty<ServerRowViewModel>();
    private string _search = "";
    private int _minPlayers;
    private int _maxPlayers = MaxPlayersLimit;
    private bool _hideDead = true;
    private bool _hideFull = true;
    private ServerSort _sort = ServerSort.Players;
    private bool _descending = true;
    private BlueprintFilter _blueprint = BlueprintFilter.All;

    public ServersViewModel(IServerListProvider provider, INotificationService notifications, IServerConnector? connector = null, TimeProvider? time = null, IFavoritesStore? favorites = null, IPingService? ping = null, IServerSettings? sourceSettings = null)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _time = time ?? TimeProvider.System;
        _connector = connector;
        _favorites = favorites;
        _ping = ping;
        if (sourceSettings is not null)
            SourceSettings = new SourceSettingsViewModel(sourceSettings, notifications, () => _ = RefreshAsync(true));

        _callbacks = new ServerRowCallbacks(LoadChart, PingRow, OnFavoriteChanged);
        Action changed = ApplyFilters;
        Groups = new FilterGroupViewModel("GROUP", Chips(("SOLO", GroupLimit.Solo), ("DUO", GroupLimit.Duo), ("TRIO", GroupLimit.Trio), ("QUAD", GroupLimit.Quad), ("UNLIM", GroupLimit.Unlimited)), false, changed);
        Types = new FilterGroupViewModel("TYPE", Chips(("VANILLA", false), ("MODDED", true)), false, changed);
        Rates = new FilterGroupViewModel("RATES", Chips(("VANILLA", ServerRate.Vanilla), ("2X", ServerRate.X2), ("3X", ServerRate.X3), ("5X", ServerRate.X5), ("10X", ServerRate.X10), ("BATTLEFIELD", ServerRate.Battlefield)), false, changed);
        Regions = new FilterGroupViewModel("REGION", Chips(("EU", ServerRegion.EU), ("NA", ServerRegion.NA), ("SA", ServerRegion.SA), ("ASIA", ServerRegion.Asia)), false, changed);
        Wipes = new FilterGroupViewModel("WIPE", Chips(("WEEKLY", WipeCycle.Weekly), ("MONTHLY", WipeCycle.Monthly)), false, changed);
        Blueprints = new FilterGroupViewModel("BP WIPE", Chips(("ALL", BlueprintFilter.All), ("WITH BP", BlueprintFilter.WithBlueprintWipe), ("NO BP", BlueprintFilter.WithoutBlueprintWipe)), true, () =>
        {
            var sel = Blueprints!.Selected<BlueprintFilter>();
            _blueprint = sel.Count == 0 ? BlueprintFilter.All : sel[0];
            ApplyFilters();
        });
        Flags = new FilterGroupViewModel("ONLY", Chips(("PVE", ServerFlag.Pve), ("PREMIUM", ServerFlag.Premium), ("OFFICIAL", ServerFlag.Official)), false, changed);
        FilterGroups = new[] { Groups, Types, Rates, Regions, Wipes, Blueprints, Flags };

        SortCommand = new RelayCommand(p => SortBy(p is ServerSort s ? s : ServerSort.Players));
        RefreshCommand = new RelayCommand(_ => _ = RefreshAsync(true), _ => !_isLoading);
        ConnectCommand = new RelayCommand(p => Connect(p as ServerRowViewModel));
        CopyCommand = new RelayCommand(p => CopyAddress(p as ServerRowViewModel));
        ResetFiltersCommand = new RelayCommand(ResetFilters);

        // Первая загрузка при открытии вкладки. Для демо-данных завершается сразу.
        _ = RefreshAsync(false);
    }

    public FilterGroupViewModel Groups { get; }
    public FilterGroupViewModel Types { get; }
    public FilterGroupViewModel Rates { get; }
    public FilterGroupViewModel Regions { get; }
    public FilterGroupViewModel Wipes { get; }
    public FilterGroupViewModel Blueprints { get; }
    public FilterGroupViewModel Flags { get; }

    public IReadOnlyList<FilterGroupViewModel> FilterGroups { get; }

    public ICommand SortCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ConnectCommand { get; }
    public ICommand CopyCommand { get; }
    public ICommand ResetFiltersCommand { get; }

    public string Title => "SERVER SEARCH";

    /// <summary>Панель ключей источника данных (null, если настройки не подключены).</summary>
    public SourceSettingsViewModel? SourceSettings { get; }

    public bool HasSourceSettings => SourceSettings is not null;

    /// <summary>Сообщение источника (например, переход со BattleMetrics на Steam).</summary>
    public const int MaxRows = 300;

    public string SourceText => $"SOURCE: {_provider.SourceName}";

    private int _matched;

    public IReadOnlyList<ServerRowViewModel> Visible
    {
        get => _visible;
        private set => SetProperty(ref _visible, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
                (RefreshCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Строка состояния: загрузка, время обновления или понятная причина ошибки.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string ResultText => _matched > _visible.Count ? $"TOP {_visible.Count} OF {_matched} MATCHES ({_all.Count} LOADED)" : $"{_visible.Count} OF {_all.Count} SERVERS";

    public string Search
    {
        get => _search;
        set
        {
            if (SetProperty(ref _search, value ?? ""))
                ApplyFilters();
        }
    }

    public int MinPlayers
    {
        get => _minPlayers;
        set
        {
            int v = Math.Clamp(value, 0, MaxPlayersLimit);
            if (SetProperty(ref _minPlayers, v))
            {
                if (_maxPlayers < v)
                {
                    _maxPlayers = v;
                    OnPropertyChanged(nameof(MaxPlayers));
                }
                OnPropertyChanged(nameof(PlayersRangeText));
                ApplyFilters();
            }
        }
    }

    public int MaxPlayers
    {
        get => _maxPlayers;
        set
        {
            int v = Math.Clamp(value, 0, MaxPlayersLimit);
            if (SetProperty(ref _maxPlayers, v))
            {
                if (_minPlayers > v)
                {
                    _minPlayers = v;
                    OnPropertyChanged(nameof(MinPlayers));
                }
                OnPropertyChanged(nameof(PlayersRangeText));
                ApplyFilters();
            }
        }
    }

    public string PlayersRangeText => $"{_minPlayers} - {_maxPlayers}";

    public bool HideDead
    {
        get => _hideDead;
        set
        {
            if (SetProperty(ref _hideDead, value))
                ApplyFilters();
        }
    }

    public bool HideFull
    {
        get => _hideFull;
        set
        {
            if (SetProperty(ref _hideFull, value))
                ApplyFilters();
        }
    }

    /// <summary>Показывать только избранные серверы из загруженного списка.</summary>
    public bool OnlyFavorites
    {
        get => _onlyFavorites;
        set
        {
            if (SetProperty(ref _onlyFavorites, value))
            {
                ApplyFilters();
            }
        }
    }

    public bool HasFavoritesStore => _favorites is not null;

    public ServerSort Sort => _sort;

    public bool SortDescending => _descending;

    public string PlayersHeader => "PLAYERS" + SortMark(ServerSort.Players);

    public string WipeHeader => "LAST WIPE" + SortMark(ServerSort.LastWipe);

    public string DropHeader => "ONLINE DECAY" + SortMark(ServerSort.Drop);

    public string PingHeader => "PING" + SortMark(ServerSort.Ping);

    private string SortMark(ServerSort s) => _sort == s ? (_descending ? " v" : " ^") : "";

    private void SortBy(ServerSort sort)
    {
        if (_sort == sort)
        {
            _descending = !_descending;
        }
        else
        {
            _sort = sort;
            _descending = sort != ServerSort.Ping;   // пинг по умолчанию от меньшего к большему
        }
        OnPropertyChanged(nameof(DropHeader));
        OnPropertyChanged(nameof(PingHeader));
        OnPropertyChanged(nameof(Sort));
        OnPropertyChanged(nameof(SortDescending));
        OnPropertyChanged(nameof(PlayersHeader));
        OnPropertyChanged(nameof(WipeHeader));
        ApplyFilters();
    }

    /// <summary>Запрос по текущим условиям. Поиск и границы онлайна уходят источнику, остальные фильтры применяются к загруженному списку.</summary>
    public ServerQuery BuildQuery(bool forceRefresh)
    {
        string? search = _provider.IsLive && _search.Trim().Length > 0 ? _search.Trim() : null;
                return new ServerQuery(search, _provider.IsLive ? _minPlayers : 0, _provider.IsLive ? _maxPlayers : MaxPlayersLimit, null, forceRefresh);
    }

    /// <summary>
    /// Загружает список. Без forceRefresh свежий кэш (моложе 10 минут) используется без запроса в сеть.
    /// Кнопка REFRESH всегда берёт свежие данные.
    /// </summary>
    public async Task RefreshAsync(bool forceRefresh)
    {
        if (_isLoading)
            return;

        IsLoading = true;
        StatusText = "LOADING SERVERS...";
        try
        {
            ServerQuery query = BuildQuery(forceRefresh);
            ServerListResult result = await _provider.GetServersAsync(query, CancellationToken.None);
            _all = result.Servers;
            if (!result.FromCache)
            {
                _histories.Clear();
                _pings.Clear();
            }
            ApplyFilters();
            string time = result.LoadedAt.ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            if (!_provider.IsLive)
                StatusText = "DEMO DATA • NOT REAL SERVERS";
            else
            {
                string extra = query.Search is null ? "" : $" • SEARCH: {query.Search.ToUpperInvariant()}";
                StatusText = result.FromCache
                    ? $"{result.Servers.Count} SERVERS FROM CACHE • SAVED {time} • PRESS REFRESH FOR FRESH DATA{extra}"
                    : $"{result.Servers.Count} SERVERS LOADED • UPDATED {time}{extra}";
            }
            if (result.Notice is not null)
            {
                StatusText = result.Notice;
                _notifications.Show(result.Notice, 5000);
            }
            OnPropertyChanged(nameof(SourceText));
            if (forceRefresh && result.Notice is null)
                _notifications.Show(_provider.IsLive ? $"LIST UPDATED • {result.Servers.Count} SERVERS" : "LIST REFRESHED • DEMO DATA ONLY");
        }
        catch (ServerSetupRequiredException ex)
        {
            _all = Array.Empty<ServerInfo>();
            ApplyFilters();
            StatusText = ex.Message;
            OnPropertyChanged(nameof(SourceText));
            SourceSettings?.Open();
        }
        catch (ServerListException ex)
        {
            StatusText = ex.Message;
            OnPropertyChanged(nameof(SourceText));
            _notifications.Show(ex.Message, 4500);
            if (ex is ServerAuthException)
                SourceSettings?.Open();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async void PingRow(ServerRowViewModel row)
    {
        if (row.IsPinging)
            return;
        if (_ping is null || !_provider.IsLive)
        {
            _notifications.Show(_provider.IsLive ? "PING IS NOT AVAILABLE" : "DEMO SERVER • NO REAL ADDRESS");
            return;
        }
        row.IsPinging = true;
        try
        {
            int? ms = await _ping.PingAsync(row.Server.Address, CancellationToken.None);
            _pings[Key(row.Server)] = ms;
            row.SetPing(ms);
            if (_sort == ServerSort.Ping)
                ApplyFilters();
        }
        finally
        {
            row.IsPinging = false;
        }
    }

    private void OnFavoriteChanged(ServerRowViewModel row)
    {
        _favorites?.Set(Key(row.Server), row.IsFavorite);
        if (_onlyFavorites && !row.IsFavorite)
            ApplyFilters();
    }

    private async void LoadChart(ServerRowViewModel row)
    {
        if (row.IsChartLoading || row.HasChart)
            return;
        row.IsChartLoading = true;
        try
        {
            IReadOnlyList<int> h = await _provider.GetOnlineHistoryAsync(row.Server, CancellationToken.None);
            _histories[Key(row.Server)] = h;
            row.SetHistory(h, _provider.HistoryCoversWeek);
            if (_sort == ServerSort.Drop)
                ApplyFilters();
        }
        catch (ServerListException ex)
        {
            _notifications.Show(ex.Message, 4000);
        }
        finally
        {
            row.IsChartLoading = false;
        }
    }

    private void Connect(ServerRowViewModel? row)
    {
        if (row is null)
            return;
        if (!_provider.IsLive)
        {
            _notifications.Show("DEMO SERVER • CONNECTING IS NOT POSSIBLE");
            return;
        }
        if (_connector is null)
        {
            _notifications.Show("CONNECT IS NOT AVAILABLE");
            return;
        }
        _notifications.Show(_connector.Connect(row.Server.Address) switch
        {
            ConnectResult.Started => "OPENING STEAM • RUST WILL START AND CONNECT",
            ConnectResult.SteamNotFound => "STEAM NOT FOUND • USE COPY AND PASTE THE ADDRESS IN THE GAME CONSOLE",
            _ => "THIS SERVER HAS NO VALID ADDRESS",
        }, 3500);
    }

    private void CopyAddress(ServerRowViewModel? row)
    {
        if (row is null)
            return;
        if (!_provider.IsLive)
        {
            _notifications.Show("DEMO SERVER • NO REAL ADDRESS");
            return;
        }
        bool ok = _connector?.CopyAddress(row.Server.Address) == true;
        _notifications.Show(ok ? $"COPIED {row.Server.Address} • IN GAME CONSOLE (F1): client.connect {row.Server.Address}" : "COULD NOT COPY THE ADDRESS", 4500);
    }

    private void ResetFilters()
    {
        foreach (FilterGroupViewModel g in FilterGroups)
            g.Clear();
        _blueprint = BlueprintFilter.All;
        _search = "";
        _minPlayers = 0;
        _maxPlayers = MaxPlayersLimit;
        _hideDead = true;
        _hideFull = true;
        bool favoritesWasOn = _onlyFavorites;
        _onlyFavorites = false;
        OnPropertyChanged(nameof(OnlyFavorites));
        OnPropertyChanged(nameof(Search));
        OnPropertyChanged(nameof(MinPlayers));
        OnPropertyChanged(nameof(MaxPlayers));
        OnPropertyChanged(nameof(PlayersRangeText));
        OnPropertyChanged(nameof(HideDead));
        OnPropertyChanged(nameof(HideFull));
        ApplyFilters();
        if (favoritesWasOn)
            _ = RefreshAsync(false);
    }

    /// <summary>Проверка одного сервера всеми условиями. Открыта для тестов.</summary>
    public bool Matches(ServerInfo s)
    {
        var groups = Groups.Selected<GroupLimit>();
        if (groups.Count > 0 && !groups.Contains(s.Group)) return false;

        var types = Types.Selected<bool>();
        if (types.Count > 0 && !types.Contains(s.IsModded)) return false;

        var rates = Rates.Selected<ServerRate>();
        if (rates.Count > 0 && !rates.Contains(s.Rate)) return false;

        var regions = Regions.Selected<ServerRegion>();
        if (regions.Count > 0 && !regions.Contains(s.Region)) return false;

        var wipes = Wipes.Selected<WipeCycle>();
        if (wipes.Count > 0 && !wipes.Contains(s.Cycle)) return false;

        if (_blueprint == BlueprintFilter.WithBlueprintWipe && !s.BlueprintWipe) return false;
        if (_blueprint == BlueprintFilter.WithoutBlueprintWipe && s.BlueprintWipe) return false;

        foreach (ServerFlag f in Flags.Selected<ServerFlag>())
        {
            bool ok = f switch { ServerFlag.Pve => s.IsPve, ServerFlag.Premium => s.IsPremium, _ => s.IsOfficial };
            if (!ok) return false;
        }
        if (_onlyFavorites && _favorites?.IsFavorite(Key(s)) != true) return false;

        if (s.Players < _minPlayers || s.Players > _maxPlayers) return false;
        if (_hideDead && s.Players < DeadThreshold) return false;
        if (_hideFull && s.Players >= s.MaxPlayers) return false;

        string q = _search.Trim();
        if (q.Length > 0 && s.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) return false;
        return true;
    }

    private void ApplyFilters()
    {
        DateTimeOffset now = _time.GetUtcNow();
        List<ServerInfo> matched = _all.Where(Matches).ToList();
        _matched = matched.Count;
        // Не больше MaxRows строк: отбор по текущей сортировке (для графика и пинга берутся самые популярные).
        IEnumerable<ServerInfo> pre = _sort == ServerSort.LastWipe
            ? (_descending ? matched.OrderByDescending(s => s.LastWipe) : matched.OrderBy(s => s.LastWipe))
            : _sort == ServerSort.Players && !_descending ? matched.OrderBy(s => s.Players) : matched.OrderByDescending(s => s.Players);
        List<ServerRowViewModel> rows = (matched.Count > MaxRows ? pre.Take(MaxRows) : pre)
            .Select(s => new ServerRowViewModel(s, now, _histories.TryGetValue(Key(s), out IReadOnlyList<int>? h) ? h : null, _callbacks,
                _favorites?.IsFavorite(Key(s)) == true, _pings.ContainsKey(Key(s)), _pings.TryGetValue(Key(s), out int? ping) ? ping : null))
            .ToList();

        IEnumerable<ServerRowViewModel> q = (_sort, _descending) switch
        {
            (ServerSort.Players, true) => rows.OrderByDescending(r => r.Server.Players),
            (ServerSort.Players, false) => rows.OrderBy(r => r.Server.Players),
            // «Последний вайп»: сначала самые свежие (descending = новые сверху).
            (ServerSort.LastWipe, true) => rows.OrderByDescending(r => r.Server.LastWipe),
            (ServerSort.LastWipe, false) => rows.OrderBy(r => r.Server.LastWipe),
            // Просадка онлайна: сначала те, у кого график загружен; без графика всегда в конце.
            (ServerSort.Drop, true) => rows.OrderBy(r => r.HasChart ? 0 : 1).ThenByDescending(r => r.DropPercent),
            (ServerSort.Drop, false) => rows.OrderBy(r => r.HasChart ? 0 : 1).ThenBy(r => r.DropPercent),
            // Пинг: без замера всегда в конце.
            (ServerSort.Ping, true) => rows.OrderBy(r => r.PingMs is null ? 1 : 0).ThenByDescending(r => r.PingMs ?? 0),
            _ => rows.OrderBy(r => r.PingMs is null ? 1 : 0).ThenBy(r => r.PingMs ?? 0),
        };
        Visible = q.ToList();
        OnPropertyChanged(nameof(ResultText));
    }

    /// <summary>Ключ сервера для избранного, пинга и истории: адрес, а если его нет, id.</summary>
    public static string Key(ServerInfo s) => s.Address.Length > 0 ? s.Address : s.Id;

    private static IEnumerable<FilterChipViewModel> Chips(params (string Label, object Value)[] items)
        => items.Select(i => new FilterChipViewModel(i.Label, i.Value));
}
