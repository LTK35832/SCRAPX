using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Демонстрационный список серверов. Названия и числа выдуманные: это не реальные серверы и не реальный онлайн.
/// Данные детерминированные, чтобы интерфейс выглядел одинаково при каждом запуске.
/// </summary>
public sealed class DemoServerListProvider : IServerListProvider
{
    private readonly TimeProvider _time;

    public DemoServerListProvider(TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;
    }

    public string SourceName => "DEMO DATA";

    public bool IsLive => false;

    public bool HistoryCoversWeek => false;

    public Task<ServerListResult> GetServersAsync(ServerQuery query, CancellationToken cancellationToken)
        => Task.FromResult(new ServerListResult(GetServers(), _time.GetUtcNow(), false));

    public Task<IReadOnlyList<int>> GetOnlineHistoryAsync(ServerInfo server, CancellationToken cancellationToken)
        => Task.FromResult(server.OnlineHistory);

    public IReadOnlyList<ServerInfo> GetServers()
    {
        DateTimeOffset now = _time.GetUtcNow();
        var rates = new[] { ServerRate.Vanilla, ServerRate.X2, ServerRate.X3, ServerRate.X5, ServerRate.X10, ServerRate.Battlefield };
        var regions = new[] { ServerRegion.EU, ServerRegion.NA, ServerRegion.SA, ServerRegion.Asia };
        var groups = new[] { GroupLimit.Solo, GroupLimit.Duo, GroupLimit.Trio, GroupLimit.Quad, GroupLimit.Unlimited };

        var list = new List<ServerInfo>();
        uint seed = 12345;
        uint Next() { seed = seed * 1664525u + 1013904223u; return seed >> 8; }

        for (int i = 1; i <= 32; i++)
        {
            ServerRate rate = rates[(int)(Next() % (uint)rates.Length)];
            ServerRegion region = i <= 14 ? ServerRegion.EU : regions[(int)(Next() % (uint)regions.Length)];
            GroupLimit group = groups[(int)(Next() % (uint)groups.Length)];
            bool modded = Next() % 4 == 0;
            WipeCycle cycle = Next() % 3 == 0 ? WipeCycle.Monthly : WipeCycle.Weekly;
            bool bpWipe = Next() % 2 == 0;
            int max = (Next() % 3) switch { 0 => 100, 1 => 200, _ => 300 };
            int hoursAgo = (int)(Next() % (uint)(cycle == WipeCycle.Weekly ? 24 * 7 : 24 * 30)) + 1;

            // Скорость «умирания»: доля онлайна, которая остаётся к текущему моменту (0.3 быстро умирает, 1.0 стабильный).
            double keep = 0.3 + (Next() % 71) / 100.0;
            int now0 = (int)(max * (0.15 + (Next() % 80) / 100.0));
            if (i % 11 == 0) now0 = 0;            // «мёртвый» сервер
            if (i % 9 == 0) now0 = max;           // полный сервер
            int peak = keep > 0 ? (int)Math.Min(max, Math.Round(now0 / keep)) : now0;
            var history = new List<int>();
            for (int p = 0; p < 14; p++)
            {
                double t = p / 13.0;
                double wobble = ((int)(Next() % 7) - 3) / 100.0;
                history.Add(Math.Clamp((int)Math.Round(peak + (now0 - peak) * t * t + max * wobble * 0.3), 0, max));
            }
            history[^1] = now0;

            string regionName = region.ToString().ToUpperInvariant();
            string rateName = rate == ServerRate.Vanilla ? "1X" : rate.ToString().ToUpperInvariant();
            string groupName = group == GroupLimit.Unlimited ? "UNLIM" : group.ToString().ToUpperInvariant();
            string name = $"Demo Server {i:00} | {regionName} {rateName} [{groupName}]" + (modded ? " [MODDED]" : "");

            list.Add(new ServerInfo(
                $"demo-{i:00}", name, now0, max, now.AddHours(-hoursAgo),
                region, group, modded, rate, cycle, bpWipe, history, $"demo{i:00}.invalid:28015"));
        }
        return list;
    }
}
