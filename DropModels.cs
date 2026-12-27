namespace SCRAPX.Models;

public enum DropPlatform
{
    Twitch,
    Kick,
}

public enum AccountKind
{
    Twitch,
    Kick,
    Steam,
}

public enum DropState
{
    InProgress,
    Ready,
    Claimed,
}

/// <summary>Один скин-награда кампании и прогресс его получения.</summary>
public sealed record DropItem(
    string Id,
    DropPlatform Platform,
    string Name,
    string Streamer,
    int RequiredMinutes,
    int WatchedMinutes,
    bool IsClaimed);

/// <summary>Сводка активной кампании.</summary>
public sealed record DropCampaign(string Title, int StreamersOnline, TimeSpan TimeLeft);

/// <summary>Привязанный аккаунт. UserName = null, если аккаунт не привязан.</summary>
public sealed record AccountLink(AccountKind Kind, string? UserName);
