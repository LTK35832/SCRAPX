using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;
using SCRAPX.Services;

namespace SCRAPX.ViewModels;

/// <summary>
/// Вкладка DROPS. Этап 1: интерфейс на демонстрационных данных.
/// Привязка аккаунтов, запуск браузера и получение наград не реализованы и честно помечены заглушками.
/// Никаких фоновых проверок и таймеров здесь нет.
/// </summary>
public sealed class DropsViewModel : ObservableObject
{
    private readonly INotificationService _notifications;
    private bool _autoClaim;

    public DropsViewModel(IDropsProvider provider, INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        var linkCommand = new RelayCommand(p => _notifications.Show(
            $"{(p as AccountViewModel)?.Link.Kind.ToString().ToUpperInvariant()} LINKING IS NOT AVAILABLE YET • DEMO DATA ONLY"));
        ClaimCommand = new RelayCommand(_ => _notifications.Show("CLAIMING IS NOT AVAILABLE YET • DEMO DATA ONLY"));
        RefreshCommand = new RelayCommand(() => _notifications.Show("REFRESH IS NOT AVAILABLE YET • DEMO DATA ONLY"));

        Accounts = provider.Accounts.Select(a => new AccountViewModel(a, linkCommand)).ToList();
        TwitchDrops = provider.Drops.Where(d => d.Platform == DropPlatform.Twitch).Select(d => new DropItemViewModel(d)).ToList();
        KickDrops = provider.Drops.Where(d => d.Platform == DropPlatform.Kick).Select(d => new DropItemViewModel(d)).ToList();

        CampaignTitle = provider.Campaign.Title;
        StreamersOnlineText = provider.Campaign.StreamersOnline.ToString();
        TimeLeftText = FormatTimeLeft(provider.Campaign.TimeLeft);
    }

    public IReadOnlyList<AccountViewModel> Accounts { get; }

    public IReadOnlyList<DropItemViewModel> TwitchDrops { get; }

    public IReadOnlyList<DropItemViewModel> KickDrops { get; }

    public string Title => "DROPS & REWARDS";

    public string Subtitle => "ACCOUNT SYNC • AUTO REWARDS";

    public string CampaignTitle { get; }

    public string StreamersOnlineText { get; }

    public string TimeLeftText { get; }

    public string StatusText => "STATUS: DEMO DATA • NO BACKGROUND CHECKS RUNNING";

    /// <summary>Переключатель AUTO-CLAIM. Пока только хранит выбор, автополучения нет.</summary>
    public bool AutoClaim
    {
        get => _autoClaim;
        set => SetProperty(ref _autoClaim, value);
    }

    public ICommand ClaimCommand { get; }

    public ICommand RefreshCommand { get; }

    /// <summary>«4d 12h 18m».</summary>
    public static string FormatTimeLeft(TimeSpan span)
    {
        if (span <= TimeSpan.Zero)
            return "ENDED";
        return span.Days > 0
            ? $"{span.Days}d {span.Hours}h {span.Minutes}m"
            : $"{span.Hours}h {span.Minutes}m";
    }
}
