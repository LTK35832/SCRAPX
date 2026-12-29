using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>Ошибка получения списка серверов. Сообщение готово для показа пользователю.</summary>
public class ServerListException : Exception
{
    public ServerListException(string message) : base(message) { }
}

/// <summary>Источник отверг ключ или токен (401/403).</summary>
public sealed class ServerAuthException : ServerListException
{
    public ServerAuthException(string message) : base(message) { }
}

/// <summary>Не настроен ни один источник данных: нужен ключ Steam или токен BattleMetrics.</summary>
public sealed class ServerSetupRequiredException : ServerListException
{
    public ServerSetupRequiredException()
        : base("NO DATA SOURCE YET • ADD A FREE STEAM KEY IN SERVER SOURCE SETTINGS") { }
}

/// <summary>
/// Источник списка серверов. Запросы делаются только при открытии вкладки и по кнопке REFRESH, без фонового опроса.
/// </summary>
public interface IServerListProvider
{
    string SourceName { get; }

    /// <summary>false: данные демонстрационные (подключение к ним невозможно).</summary>
    bool IsLive { get; }

    /// <summary>true: история онлайна покрывает ровно последние 7 дней (можно ставить отметку вайпа). false: история неполная или строится локально.</summary>
    bool HistoryCoversWeek { get; }

    /// <summary>Список серверов по запросу (поиск, границы онлайна, список id).</summary>
    Task<ServerListResult> GetServersAsync(ServerQuery query, CancellationToken cancellationToken);

    /// <summary>Онлайн сервера по времени (от старого значения к новому), для графика «как быстро сервер умирает».</summary>
    Task<IReadOnlyList<int>> GetOnlineHistoryAsync(ServerInfo server, CancellationToken cancellationToken);
}
