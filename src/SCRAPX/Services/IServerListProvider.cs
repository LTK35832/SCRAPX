using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Источник списка серверов. Сейчас реализован демонстрационными данными.
/// Реальный источник (BattleMetrics) будет подключён отдельным этапом, только по запросу пользователя, без фонового опроса.
/// </summary>
public interface IServerListProvider
{
    string SourceName { get; }

    IReadOnlyList<ServerInfo> GetServers();
}
