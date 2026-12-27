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
    string Address);
