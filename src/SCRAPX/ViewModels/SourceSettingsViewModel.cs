using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Services;

namespace SCRAPX.ViewModels;

/// <summary>
/// Панель «источник данных» на вкладке SERVERS: ключ Steam (бесплатный) и необязательный токен BattleMetrics.
/// Ключи не показываются: после сохранения видны только последние 4 символа.
/// </summary>
public sealed class SourceSettingsViewModel : ObservableObject
{
    private readonly IServerSettings _settings;
    private readonly INotificationService _notifications;
    private readonly Action _changed;
    private bool _isOpen;
    private string _steamKeyInput = "";
    private string _tokenInput = "";

    public SourceSettingsViewModel(IServerSettings settings, INotificationService notifications, Action changed)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _changed = changed ?? throw new ArgumentNullException(nameof(changed));
        ToggleCommand = new RelayCommand(_ => IsOpen = !IsOpen);
        SaveCommand = new RelayCommand(_ => Save());
        ClearCommand = new RelayCommand(_ => Clear());
    }

    public ICommand ToggleCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand ClearCommand { get; }

    public bool IsOpen
    {
        get => _isOpen;
        set => SetProperty(ref _isOpen, value);
    }

    public string SteamKeyInput
    {
        get => _steamKeyInput;
        set => SetProperty(ref _steamKeyInput, value ?? "");
    }

    public string TokenInput
    {
        get => _tokenInput;
        set => SetProperty(ref _tokenInput, value ?? "");
    }

    public string SteamStatus => _settings.SteamKey is { } k ? $"STEAM KEY: SAVED ({ServerSettingsValidation.Mask(k)})" : "STEAM KEY: NOT SET";

    public string TokenStatus => _settings.BattleMetricsToken is { } t ? $"BATTLEMETRICS TOKEN: SAVED ({ServerSettingsValidation.Mask(t)})" : "BATTLEMETRICS TOKEN: NOT SET (OPTIONAL, PAID)";

    public string HelpText => "FREE STEAM KEY: steamcommunity.com/dev/apikey (DOMAIN: localhost). KEYS ARE STORED ON THIS PC IN PLAIN TEXT: NEVER SHARE THEM.";

    /// <summary>Показывает панель, когда источник ещё не настроен.</summary>
    public void Open() => IsOpen = true;

    private void Save()
    {
        string steam = _steamKeyInput.Trim();
        string token = _tokenInput.Trim();
        if (steam.Length == 0 && token.Length == 0)
        {
            _notifications.Show("PASTE A KEY OR A TOKEN FIRST");
            return;
        }
        if (steam.Length > 0 && !ServerSettingsValidation.IsValidSteamKey(steam))
        {
            _notifications.Show("THAT DOES NOT LOOK LIKE A STEAM KEY (32 LETTERS AND DIGITS)", 4500);
            return;
        }
        if (token.Length > 0 && !ServerSettingsValidation.IsValidToken(token))
        {
            _notifications.Show("THAT DOES NOT LOOK LIKE A BATTLEMETRICS TOKEN", 4500);
            return;
        }
        if (steam.Length > 0)
            _settings.SetSteamKey(steam);
        if (token.Length > 0)
            _settings.SetBattleMetricsToken(token);
        SteamKeyInput = "";
        TokenInput = "";
        Refresh();
        _notifications.Show("SAVED • LOADING SERVERS");
        _changed();
    }

    private void Clear()
    {
        _settings.SetSteamKey(null);
        _settings.SetBattleMetricsToken(null);
        SteamKeyInput = "";
        TokenInput = "";
        Refresh();
        _notifications.Show("KEYS REMOVED FROM THIS PC");
        _changed();
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(SteamStatus));
        OnPropertyChanged(nameof(TokenStatus));
    }
}
