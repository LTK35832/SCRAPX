using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Источник данных вкладки DROPS. Сейчас реализован демонстрационными данными.
/// Реальная реализация (аккаунты, браузер, Twitch и Kick) будет добавлена отдельным этапом.
/// </summary>
public interface IDropsProvider
{
    DropCampaign Campaign { get; }

    IReadOnlyList<AccountLink> Accounts { get; }

    IReadOnlyList<DropItem> Drops { get; }
}
