using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>Демонстрационные данные вкладки DROPS. Это не реальные кампании и не реальный прогресс.</summary>
public sealed class DemoDropsProvider : IDropsProvider
{
    public DropCampaign Campaign { get; } =
        new("DEMO CAMPAIGN", 18, new TimeSpan(4, 12, 18, 0));

    public IReadOnlyList<AccountLink> Accounts { get; } = new[]
    {
        new AccountLink(AccountKind.Twitch, null),
        new AccountLink(AccountKind.Kick, null),
        new AccountLink(AccountKind.Steam, null),
    };

    public IReadOnlyList<DropItem> Drops { get; } = new[]
    {
        new DropItem("t1", DropPlatform.Twitch, "AK-47 | TWITCH RIVALS", "", 240, 240, false),
        new DropItem("t2", DropPlatform.Twitch, "HAZMAT SUIT | POSTY", "", 120, 120, false),
        new DropItem("t3", DropPlatform.Twitch, "GARAGE DOOR | WILLJ", "", 120, 86, false),
        new DropItem("t4", DropPlatform.Twitch, "METAL FACEMASK | TRAUSI", "", 120, 54, false),
        new DropItem("k1", DropPlatform.Kick, "TOOL BOX | BLOOPRINT", "", 120, 120, false),
        new DropItem("k2", DropPlatform.Kick, "SHEET METAL DOOR | COCONUTB", "", 120, 21, false),
        new DropItem("k3", DropPlatform.Kick, "HATCHET | HJUNE", "", 120, 120, false),
        new DropItem("k4", DropPlatform.Kick, "SLEEPING BAG | GENERAL", "", 60, 60, true),
    };
}
