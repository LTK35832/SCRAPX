using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;
using SCRAPX.Services;

namespace SCRAPX.ViewModels;

public enum ServerSort { Players, LastWipe }

/// <summary>
/// Вкладка SERVERS: поиск и фильтры по списку серверов. Фильтрация и сортировка реальные, данные пока демонстрационные.
/// Список запрашивается только при открытии и по кнопке REFRESH, без фонового опроса.
/// </summary>
public sealed class ServersViewModel : ObservableObject
{
    /// <summary>Сервер с онлайном меньше этого значения считается «мёртвым».</summary>
    public const int DeadThreshold = 5;

    public const int MaxPlayersLimit = 500;

    private readonly IServerListProvider _provider;
    private readonly INotificationService _notifications;
    private readonly TimeProvider _time;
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

    public ServersViewModel(IServerListProvider provider, INotificationService notifications, TimeProvider? time = null)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _time = time ?? TimeProvider.System;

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
        FilterGroups = new[] { Groups, Types, Rates, Regions, Wipes, Blueprints };

        SortCommand = new RelayCommand(p => SortBy(p is ServerSort s ? s : ServerSort.Players));
        RefreshCommand = new RelayCommand(Refresh);
        ConnectCommand = new RelayCommand(_ => _notifications.Show("CONNECT IS NOT AVAILABLE YET • DEMO DATA ONLY"));
        ResetFiltersCommand = new RelayCommand(ResetFilters);

        _all = _provider.GetServers();
        ApplyFilters();
    }

    public FilterGroupViewModel Groups { get; }
    public FilterGroupViewModel Types { get; }
    public FilterGroupViewModel Rates { get; }
    public FilterGroupViewModel Regions { get; }
    public FilterGroupViewModel Wipes { get; }
    public FilterGroupViewModel Blueprints { get; }

    public IReadOnlyList<FilterGroupViewModel> FilterGroups { get; }

    public ICommand SortCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ConnectCommand { get; }
    public ICommand ResetFiltersCommand { get; }

    public string Title => "SERVER SEARCH";

    public string SourceText => $"SOURCE: {_provider.SourceName}";

    public IReadOnlyList<ServerRowViewModel> Visible
    {
        get => _visible;
        private set => SetProperty(ref _visible, value);
    }

    public string ResultText => $"{_visible.Count} OF {_all.Count} SERVERS";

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

    public ServerSort Sort => _sort;

    public bool SortDescending => _descending;

    public string PlayersHeader => "PLAYERS" + SortMark(ServerSort.Players);

    public string WipeHeader => "LAST WIPE" + SortMark(ServerSort.LastWipe);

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
            _descending = true;
        }
        OnPropertyChanged(nameof(Sort));
        OnPropertyChanged(nameof(SortDescending));
        OnPropertyChanged(nameof(PlayersHeader));
        OnPropertyChanged(nameof(WipeHeader));
        ApplyFilters();
    }

    private void Refresh()
    {
        _all = _provider.GetServers();
        ApplyFilters();
        _notifications.Show("LIST REFRESHED • DEMO DATA ONLY");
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
        OnPropertyChanged(nameof(Search));
        OnPropertyChanged(nameof(MinPlayers));
        OnPropertyChanged(nameof(MaxPlayers));
        OnPropertyChanged(nameof(PlayersRangeText));
        OnPropertyChanged(nameof(HideDead));
        OnPropertyChanged(nameof(HideFull));
        ApplyFilters();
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
        IEnumerable<ServerInfo> q = _all.Where(Matches);
        q = (_sort, _descending) switch
        {
            (ServerSort.Players, true) => q.OrderByDescending(s => s.Players),
            (ServerSort.Players, false) => q.OrderBy(s => s.Players),
            // «Последний вайп»: по возрасту. Сначала самые свежие (descending = новые сверху).
            (ServerSort.LastWipe, true) => q.OrderByDescending(s => s.LastWipe),
            _ => q.OrderBy(s => s.LastWipe),
        };
        Visible = q.Select(s => new ServerRowViewModel(s, now)).ToList();
        OnPropertyChanged(nameof(ResultText));
    }

    private static IEnumerable<FilterChipViewModel> Chips(params (string Label, object Value)[] items)
        => items.Select(i => new FilterChipViewModel(i.Label, i.Value));
}
