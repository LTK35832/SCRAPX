using System.Globalization;
using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Строка таблицы серверов: готовые тексты и данные мини-графика «просадки онлайна».</summary>
public sealed class ServerRowViewModel : ObservableObject
{
    public const double ChartWidth = 150;
    public const double ChartHeight = 30;

    public ServerRowViewModel(ServerInfo server, DateTimeOffset now)
    {
        Server = server ?? throw new ArgumentNullException(nameof(server));
        LastWipeText = FormatAge(now - server.LastWipe);
        ChartLinePoints = BuildLine(server.OnlineHistory, server.MaxPlayers);
        ChartAreaPoints = $"0,{Fmt(ChartHeight)} {ChartLinePoints} {Fmt(ChartWidth)},{Fmt(ChartHeight)}";
    }

    public ServerInfo Server { get; }

    public string Name => Server.Name;

    public string StatusText => "ONLINE";

    public string PlayersText => $"{Server.Players} / {Server.MaxPlayers}";

    public string LastWipeText { get; }

    public string ChartLinePoints { get; }

    public string ChartAreaPoints { get; }

    /// <summary>Падение онлайна от начала истории до сейчас в процентах (0, если онлайн не падал).</summary>
    public int DropPercent
    {
        get
        {
            IReadOnlyList<int> h = Server.OnlineHistory;
            int first = h.Count > 0 ? h[0] : 0;
            int last = h.Count > 0 ? h[^1] : 0;
            return first <= 0 || last >= first ? 0 : (int)Math.Round((first - last) * 100.0 / first);
        }
    }

    public string DropTooltip => DropPercent == 0 ? "ONLINE IS STABLE OR GROWING" : $"ONLINE DROPPED BY {DropPercent}% OVER THE PERIOD";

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
