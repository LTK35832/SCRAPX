using System.Globalization;
using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Действия строки, которые выполняет вкладка (загрузка графика, пинг, избранное).</summary>
public sealed record ServerRowCallbacks(Action<ServerRowViewModel>? LoadChart, Action<ServerRowViewModel>? Ping, Action<ServerRowViewModel>? FavoriteChanged);

/// <summary>Строка таблицы серверов: готовые тексты, график «просадки онлайна», пинг, избранное и карточка.</summary>
public sealed class ServerRowViewModel : ObservableObject
{
    public const double ChartWidth = 150;
    public const double ChartHeight = 30;

    /// <summary>Период, за который загружается история онлайна.</summary>
    public static readonly TimeSpan HistoryWindow = TimeSpan.FromDays(7);

    /// <summary>Даты вайпа раньше этой считаются «неизвестно» (метка BattleMetricsParser.UnknownWipe).</summary>
    private static readonly DateTimeOffset UnknownWipeLimit = new(2010, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly DateTimeOffset _now;
    private readonly ServerRowCallbacks? _callbacks;
    private IReadOnlyList<int> _history;
    private bool _historyCoversWindow;
    private bool _isChartLoading;
    private bool _isFavorite;
    private int? _pingMs;
    private bool _pingDone;
    private bool _isPinging;
    private bool _isExpanded;

    public ServerRowViewModel(ServerInfo server, DateTimeOffset now, IReadOnlyList<int>? history = null, ServerRowCallbacks? callbacks = null,
        bool isFavorite = false, bool pingDone = false, int? pingMs = null)
    {
        Server = server ?? throw new ArgumentNullException(nameof(server));
        _now = now;
        _callbacks = callbacks;
        LastWipeText = server.LastWipe <= UnknownWipeLimit ? "UNKNOWN" : FormatAge(now - server.LastWipe);
        NextWipeText = server.NextWipe is { } next && next > now ? "in " + FormatSpan(next - now) : "-";
        _history = history ?? server.OnlineHistory;
        _historyCoversWindow = history is { Count: >= 2 };
        _isFavorite = isFavorite;
        _pingDone = pingDone;
        _pingMs = pingMs;

        LoadChartCommand = new RelayCommand(_ => _callbacks?.LoadChart?.Invoke(this), _ => !_isChartLoading && !HasChart);
        PingCommand = new RelayCommand(_ => _callbacks?.Ping?.Invoke(this), _ => !_isPinging);
        ToggleFavoriteCommand = new RelayCommand(_ =>
        {
            IsFavorite = !_isFavorite;
            _callbacks?.FavoriteChanged?.Invoke(this);
        });
        ToggleDetailsCommand = new RelayCommand(_ => IsExpanded = !_isExpanded);
    }

    public ServerInfo Server { get; }

    public string Name => Server.Name;

    public string PlayersText => $"{Server.Players} / {Server.MaxPlayers}";

    public string LastWipeText { get; }

    public string NextWipeText { get; }

    public ICommand LoadChartCommand { get; }

    public ICommand PingCommand { get; }

    public ICommand ToggleFavoriteCommand { get; }

    public ICommand ToggleDetailsCommand { get; }

    public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (SetProperty(ref _isFavorite, value))
                OnPropertyChanged(nameof(FavoriteTooltip));
        }
    }

    public string FavoriteTooltip => _isFavorite ? "Remove from favorites" : "Add to favorites";

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    // ---- пинг ----

    public int? PingMs => _pingMs;

    public bool PingDone => _pingDone;

    public bool IsPinging
    {
        get => _isPinging;
        set
        {
            if (SetProperty(ref _isPinging, value))
            {
                OnPropertyChanged(nameof(PingText));
                (PingCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string PingText => _isPinging ? "..." : !_pingDone ? "PING" : _pingMs is { } ms ? $"{ms} ms" : "NO REPLY";

    public void SetPing(int? ms)
    {
        _pingMs = ms;
        _pingDone = true;
        OnPropertyChanged(nameof(PingMs));
        OnPropertyChanged(nameof(PingDone));
        OnPropertyChanged(nameof(PingText));
    }

    // ---- график ----

    /// <summary>true, когда история онлайна загружена и график можно рисовать.</summary>
    public bool HasChart => _history.Count >= 2;

    public bool IsChartLoading
    {
        get => _isChartLoading;
        set
        {
            if (SetProperty(ref _isChartLoading, value))
                (LoadChartCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    public IReadOnlyList<int> History => _history;

    public void SetHistory(IReadOnlyList<int> history, bool coversWeek = true)
    {
        _history = history ?? Array.Empty<int>();
        _historyCoversWindow = coversWeek && _history.Count >= 2;
        OnPropertyChanged(nameof(History));
        OnPropertyChanged(nameof(HasChart));
        OnPropertyChanged(nameof(ChartLinePoints));
        OnPropertyChanged(nameof(ChartAreaPoints));
        OnPropertyChanged(nameof(DropPercent));
        OnPropertyChanged(nameof(PeakPlayers));
        OnPropertyChanged(nameof(DropTooltip));
        OnPropertyChanged(nameof(HasWipeMarker));
        OnPropertyChanged(nameof(WipeMarkerX));
        (LoadChartCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    public string ChartLinePoints => BuildLine(_history, Server.MaxPlayers);

    public string ChartAreaPoints => $"0,{Fmt(ChartHeight)} {ChartLinePoints} {Fmt(ChartWidth)},{Fmt(ChartHeight)}";

    /// <summary>Максимум онлайна за период (0, если истории нет).</summary>
    public int PeakPlayers => _history.Count > 0 ? _history.Max() : 0;

    /// <summary>Положение вертикальной отметки вайпа на графике (0..150). Только если история покрывает 7 дней и вайп был в этом окне.</summary>
    public double WipeMarkerX => ComputeWipeMarkerX(_now, Server.LastWipe, _historyCoversWindow);

    public bool HasWipeMarker => WipeMarkerX >= 0;

    public static double ComputeWipeMarkerX(DateTimeOffset now, DateTimeOffset lastWipe, bool historyCoversWindow)
    {
        if (!historyCoversWindow || lastWipe <= UnknownWipeLimit)
            return -1;
        TimeSpan age = now - lastWipe;
        if (age < TimeSpan.Zero || age > HistoryWindow)
            return -1;
        return Math.Round(ChartWidth * (1 - age.TotalSeconds / HistoryWindow.TotalSeconds), 1);
    }

    /// <summary>Падение онлайна от начала истории до сейчас в процентах (0, если онлайн не падал).</summary>
    public int DropPercent
    {
        get
        {
            IReadOnlyList<int> h = _history;
            int first = h.Count > 0 ? h[0] : 0;
            int last = h.Count > 0 ? h[^1] : 0;
            return first <= 0 || last >= first ? 0 : (int)Math.Round((first - last) * 100.0 / first);
        }
    }

    public string DropTooltip => !HasChart ? "CLICK SHOW CHART TO LOAD THE ONLINE HISTORY (LAST 7 DAYS)"
        : $"PEAK {PeakPlayers} • NOW {_history[^1]} • " + (DropPercent == 0 ? "ONLINE IS STABLE OR GROWING" : $"DROPPED BY {DropPercent}% OVER THE PERIOD")
          + (HasWipeMarker ? " • LINE = LAST WIPE" : "");

    // ---- карточка сервера ----

    /// <summary>Строки раскрывающейся карточки. Показываются только известные данные.</summary>
    public IReadOnlyList<string> DetailLines
    {
        get
        {
            var lines = new List<string>
            {
                $"ADDRESS: {(string.IsNullOrEmpty(Server.Address) ? "UNKNOWN" : Server.Address)}",
                $"RATES: {RateName(Server.Rate)} • GROUP: {GroupName(Server.Group)} • REGION: {Server.Region.ToString().ToUpperInvariant()}",
                $"WIPE: {Server.Cycle.ToString().ToUpperInvariant()} • BP WIPE: {(Server.BlueprintWipe ? "YES" : "NO")} • LAST: {LastWipeText} • NEXT: {NextWipeText}",
                $"TYPE: {(Server.IsModded ? "MODDED" : "VANILLA")}" + (Server.IsOfficial ? " • OFFICIAL" : "") + (Server.IsPremium ? " • PREMIUM" : "") + (Server.IsPve ? " • PVE" : ""),
            };
            if (!string.IsNullOrEmpty(Server.Map))
                lines.Add($"MAP: {Server.Map}");
            if (!string.IsNullOrEmpty(Server.Website))
                lines.Add($"WEBSITE: {Server.Website}");
            if (!string.IsNullOrEmpty(Server.Description))
                lines.Add(Server.Description);
            return lines;
        }
    }

    public static string RateName(ServerRate r) => r switch { ServerRate.Vanilla => "1X", ServerRate.Battlefield => "BATTLEFIELD", _ => r.ToString().ToUpperInvariant() };

    public static string GroupName(GroupLimit g) => g == GroupLimit.Unlimited ? "UNLIMITED" : g.ToString().ToUpperInvariant();

    /// <summary>«3d 4h», «5h 10m», «12m».</summary>
    public static string FormatSpan(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
            span = TimeSpan.Zero;
        if (span.TotalHours < 1)
            return $"{Math.Max(1, (int)span.TotalMinutes)}m";
        if (span.TotalDays < 1)
            return $"{(int)span.TotalHours}h {span.Minutes}m";
        return $"{(int)span.TotalDays}d {span.Hours}h";
    }

    /// <summary>«2h ago», «1d 4h ago», «45m ago».</summary>
    public static string FormatAge(TimeSpan age)
    {
        if (age < TimeSpan.Zero)
            age = TimeSpan.Zero;
        if (age.TotalHours < 1)
            return $"{Math.Max(1, (int)age.TotalMinutes)}m ago";
        if (age.TotalDays < 1)
            return $"{(int)age.TotalHours}h ago";
        int d = (int)age.TotalDays, h = age.Hours;
        return h == 0 ? $"{d}d ago" : $"{d}d {h}h ago";
    }

    /// <summary>Точки линии графика в системе координат мини-графика. Шкала от 0 до максимума слотов: форма честно отражает падение.</summary>
    public static string BuildLine(IReadOnlyList<int> history, int maxPlayers)
    {
        if (history.Count < 2)
            return $"0,{Fmt(ChartHeight - 1)} {Fmt(ChartWidth)},{Fmt(ChartHeight - 1)}";
        double scale = Math.Max(1, Math.Max(maxPlayers, history.Max()));
        double step = ChartWidth / (history.Count - 1);
        var pts = new List<string>(history.Count);
        for (int i = 0; i < history.Count; i++)
        {
            double y = (ChartHeight - 1) - Math.Clamp(history[i] / scale, 0, 1) * (ChartHeight - 2);
            pts.Add($"{Fmt(i * step)},{Fmt(y)}");
        }
        return string.Join(" ", pts);
    }

    private static string Fmt(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
}
