namespace SCRAPX.Models;

public enum GroupLimit { Solo, Duo, Trio, Quad, Unlimited }

public enum ServerRegion { EU, NA, SA, Asia }

public enum ServerRate { Vanilla, X2, X3, X5, X10, Battlefield }

public enum WipeCycle { Weekly, Monthly }

/// <summary>Фильтр по вайпу блюпринтов (BP): все серверы, только с вайпом BP, только без него.</summary>
public enum BlueprintFilter { All, WithBlueprintWipe, WithoutBlueprintWipe }

/// <summary>Один игровой сервер. OnlineHistory: онлайн по времени, от старого значения к новому (минимум 2 точки).</summary>
public sealed record ServerInfo(
    string Id,
    string Name,
    int Players,
    int MaxPlayers,
    DateTimeOffset LastWipe,
    ServerRegion Region,
    GroupLimit Group,
    bool IsModded,
    ServerRate Rate,
    WipeCycle Cycle,
    bool BlueprintWipe,
    IReadOnlyList<int> OnlineHistory,
    string Address,
    DateTimeOffset? NextWipe = null,
    string? Description = null,
    string? Website = null,
    string? Map = null,
    bool IsPve = false,
    bool IsPremium = false,
    bool IsOfficial = false);

/// <summary>Дополнительные отметки сервера для фильтра: выбранные условия должны выполняться все сразу.</summary>
public enum ServerFlag { Pve, Premium, Official }

/// <summary>
/// Параметры запроса списка. Players: нижняя и верхняя границы онлайна, 0 и 500 означают «без ограничения».
/// Ids: показать именно эти серверы (избранные). ForceRefresh: не использовать кэш.
/// </summary>
public sealed record ServerQuery(string? Search = null, int MinPlayers = 0, int MaxPlayers = 500, IReadOnlyList<string>? Ids = null, bool ForceRefresh = false)
{
    /// <summary>Обычный запрос «самые популярные серверы»: только он кэшируется.</summary>
    public bool IsDefault => string.IsNullOrWhiteSpace(Search) && MinPlayers <= 0 && MaxPlayers >= 500 && (Ids is null || Ids.Count == 0);
}

/// <summary>Результат загрузки списка: сами серверы, время получения данных и признак «взято из кэша».</summary>
public sealed record ServerListResult(IReadOnlyList<ServerInfo> Servers, DateTimeOffset LoadedAt, bool FromCache, string? Notice = null);
