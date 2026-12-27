using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;
using SCRAPX.Services;
using SCRAPX.Services.Browser;

namespace SCRAPX.ViewModels;

/// <summary>
/// Вкладка DROPS. Привязка аккаунтов Twitch и Kick работает через обычный браузер пользователя.
/// Список дропов и получение наград пока демонстрационные и помечены заглушками.
/// Проверка входа выполняется только при открытии вкладки и по кнопке REFRESH, фоновых таймеров нет.
/// </summary>
public sealed class DropsViewModel : ObservableObject
{
    private readonly INotificationService _notifications;
    private readonly IAccountService _accountService;
    private bool _autoClaim;
    private bool _isRefreshing;

    public DropsViewModel(IDropsProvider provider, IAccountService accountService, INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        var linkCommand = new RelayCommand(p => _ = LinkAsync(p as AccountViewModel));
        ClaimCommand = new RelayCommand(_ => _notifications.Show("CLAIMING IS NOT AVAILABLE YET • DEMO DATA ONLY"));
        RefreshCommand = new RelayCommand(() => _ = RefreshAccountsAsync(showResult: true));

        Accounts = provider.Accounts.Select(a => new AccountViewModel(a, linkCommand)).ToList();
        TwitchDrops = provider.Drops.Where(d => d.Platform == DropPlatform.Twitch).Select(d => new DropItemViewModel(d)).ToList();
        KickDrops = provider.Drops.Where(d => d.Platform == DropPlatform.Kick).Select(d => new DropItemViewModel(d)).ToList();

        CampaignTitle = provider.Campaign.Title;
        StreamersOnlineText = provider.Campaign.StreamersOnline.ToString();
        TimeLeftText = FormatTimeLeft(provider.Campaign.TimeLeft);

        _ = RefreshAccountsAsync(showResult: false);
    }

    public IReadOnlyList<AccountViewModel> Accounts { get; }

    public IReadOnlyList<DropItemViewModel> TwitchDrops { get; }

    public IReadOnlyList<DropItemViewModel> KickDrops { get; }

    public string Title => "DROPS & REWARDS";

    public string Subtitle => "ACCOUNT SYNC • AUTO REWARDS";

    public string CampaignTitle { get; }

    public string StreamersOnlineText { get; }

    public string TimeLeftText { get; }

    public string StatusText => "STATUS: DEMO DROPS LIST • ACCOUNTS CHECKED ON DEMAND ONLY";

    /// <summary>Переключатель AUTO-CLAIM. Пока только хранит выбор, автополучения нет.</summary>
    public bool AutoClaim
    {
        get => _autoClaim;
        set => SetProperty(ref _autoClaim, value);
    }

    public ICommand ClaimCommand { get; }

    public ICommand RefreshCommand { get; }

    /// <summary>Открывает обычное окно браузера для входа, ждёт его закрытия и обновляет статус аккаунта.</summary>
    private async Task LinkAsync(AccountViewModel? account)
    {
        if (account is null || account.IsBusy)
            return;

        string name = account.Link.Kind.ToString().ToUpperInvariant();
        account.IsBusy = true;
        try
        {
            _notifications.Show(account.Link.Kind == AccountKind.Steam
                ? "BROWSER OPENED • LINK STEAM ON THE FACEPUNCH PAGE, THEN CLOSE THE WINDOW"
                : $"BROWSER OPENED • LOG IN TO {name}, THEN CLOSE THE WINDOW", 6000);

            AccountLink result = await _accountService.LoginAsync(account.Link.Kind);
            account.Update(result);

            _notifications.Show(account.Link.Kind == AccountKind.Steam
                ? "FACEPUNCH PAGE CLOSED • STEAM LINK STATUS IS NOT CHECKED BY SCRAPX"
                : result.UserName is null
                    ? $"{name} NOT LINKED • LOG IN, THEN CLOSE THE BROWSER WINDOW"
                    : $"{name} LINKED: {result.UserName}", 4000);
        }
        catch (BrowserNotFoundException)
        {
            _notifications.Show("BRAVE, CHROME OR EDGE NOT FOUND • INSTALL ONE OF THEM", 5000);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.Show($"{name} ERROR: {ex.Message}".ToUpperInvariant(), 5000);
        }
        finally
        {
            account.IsBusy = false;
        }
    }

    /// <summary>Проверяет вход в Twitch и Kick по профилю SCRAPX. Запускается при открытии вкладки и по кнопке REFRESH.</summary>
    private async Task RefreshAccountsAsync(bool showResult)
    {
        if (_isRefreshing)
            return;
        _isRefreshing = true;
        try
        {
            foreach (AccountViewModel account in Accounts.Where(a => a.Link.Kind != AccountKind.Steam))
            {
                if (account.IsBusy)
                    continue;
                try
                {
                    account.Update(await _accountService.CheckAsync(account.Link.Kind));
                }
                catch (BrowserNotFoundException)
                {
                    if (showResult)
                        _notifications.Show("BRAVE, CHROME OR EDGE NOT FOUND • INSTALL ONE OF THEM", 5000);
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    if (showResult)
                        _notifications.Show($"{account.Link.Kind} CHECK FAILED: {ex.Message}".ToUpperInvariant(), 5000);
                }
            }
            if (showResult)
                _notifications.Show("ACCOUNTS CHECKED • DROPS LIST IS STILL DEMO DATA");
        }
        finally
        {
            _isRefreshing = false;
        }
    }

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
