using System.IO;
using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Services;
using SCRAPX.Services.Game;

namespace SCRAPX.ViewModels;

/// <summary>
/// Вкладка TWEAKS. Записывает консольные команды в client.cfg до входа в игру.
/// Перед записью делается резервная копия вне папки игры; при запущенной игре запись отклоняется.
/// </summary>
public class TweaksViewModel : ObservableObject
{
    public const string ConfigFile = "client.cfg";

    private readonly GameConfigService _service;
    private readonly Func<string?> _findCfgDir;
    private readonly INotificationService _notifications;
    private string? _cfgDir;
    private bool _isModified;

    private readonly string _title;
    private readonly string _subtitle;

    public TweaksViewModel(GameConfigService service, Func<string?> findCfgDir, INotificationService notifications)
        : this(service, findCfgDir, notifications, "TWEAKS", "SETTINGS ARE WRITTEN TO client.cfg BEFORE YOU START THE GAME", null)
    {
    }

    protected TweaksViewModel(GameConfigService service, Func<string?> findCfgDir, INotificationService notifications, string title, string subtitle, Func<Action, IReadOnlyList<TweakViewModel>>? tweakFactory)
    {
        _title = title;
        _subtitle = subtitle;
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _findCfgDir = findCfgDir ?? throw new ArgumentNullException(nameof(findCfgDir));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        Tweaks = tweakFactory is not null ? tweakFactory(MarkModified) : new List<TweakViewModel>
        {
            new("FAST ALT",
                "Removes the smooth camera return after you release ALT (free look). The camera snaps back to the aim direction at once. Turn it off to get the game default back.",
                "client.headlerp_inertia", "false", "true", isVerified: false, changed: MarkModified),
        };

        ApplyCommand = new RelayCommand(Apply);
        RestoreCommand = new RelayCommand(Restore);
        ReloadCommand = new RelayCommand(Reload);

        Reload();
    }

    public IReadOnlyList<TweakViewModel> Tweaks { get; }

    public ICommand ApplyCommand { get; }

    public ICommand RestoreCommand { get; }

    public ICommand ReloadCommand { get; }

    public string Title => _title;

    public string Subtitle => _subtitle;

    public bool IsGameFolderFound => _cfgDir is not null;

    public string FolderStatusText => _cfgDir is null
        ? "RUST CFG FOLDER NOT FOUND • INSTALL RUST VIA STEAM OR START STEAM ONCE"
        : "RUST CFG FOLDER FOUND • A BACKUP IS MADE BEFORE EVERY SAVE";

    public string NoteText => "RUST REWRITES client.cfg WHEN YOU QUIT THE GAME. IF A TWEAK RESETS AFTER YOU PLAYED, THE GAME DOES NOT KEEP THAT COMMAND.";

    public bool IsModified => _isModified;

    public string SummaryText => _isModified ? "MODIFIED • NOT SAVED" : "NO CHANGES";

    /// <summary>Значения для записи: команда → значение.</summary>
    public IReadOnlyDictionary<string, string?> CurrentValues => Tweaks.Where(t => t.NeedsWrite).ToDictionary(t => t.Command, t => t.Value);

    private void MarkModified()
    {
        _isModified = true;
        OnPropertyChanged(nameof(IsModified));
        OnPropertyChanged(nameof(SummaryText));
    }

    private void Reload()
    {
        _cfgDir = SafeFind();
        if (_cfgDir is not null)
        {
            try
            {
                IReadOnlyDictionary<string, string> values = GameConfigService.Read(_cfgDir, ConfigFile, Tweaks.Select(t => t.Command));
                foreach (TweakViewModel t in Tweaks)
                    t.Load(values.TryGetValue(t.Command, out string? v) && string.Equals(v, t.OnValue, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Файл не читается: показываем значения по умолчанию, запись это не затрагивает.
            }
        }
        _isModified = false;
        OnPropertyChanged(nameof(IsGameFolderFound));
        OnPropertyChanged(nameof(FolderStatusText));
        OnPropertyChanged(nameof(IsModified));
        OnPropertyChanged(nameof(SummaryText));
    }

    private string? SafeFind()
    {
        try
        {
            return _findCfgDir();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void Apply()
    {
        _cfgDir ??= SafeFind();
        if (_cfgDir is null)
        {
            _notifications.Show("RUST FOLDER NOT FOUND • NOTHING WAS SAVED");
            return;
        }

        try
        {
            ConfigApplyResult result = _service.Apply(_cfgDir, ConfigFile, CurrentValues);
            foreach (TweakViewModel t in Tweaks)
                t.Commit();
            _isModified = false;
            OnPropertyChanged(nameof(IsModified));
            OnPropertyChanged(nameof(SummaryText));
            _notifications.Show(result.Changed == 0 ? "ALREADY UP TO DATE • NOTHING CHANGED" : "SAVED TO client.cfg • BACKUP CREATED • START RUST TO USE IT");
        }
        catch (GameRunningException)
        {
            _notifications.Show("RUST IS RUNNING • CLOSE THE GAME, THEN SAVE", 4500);
        }
        catch (CfgFolderNotFoundException)
        {
            _notifications.Show("RUST CFG FOLDER NOT FOUND • NOTHING WAS SAVED");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _notifications.Show("COULD NOT WRITE client.cfg • NOTHING WAS CHANGED", 4500);
        }
    }

    private void Restore()
    {
        _cfgDir ??= SafeFind();
        if (_cfgDir is null)
        {
            _notifications.Show("RUST FOLDER NOT FOUND • NOTHING TO RESTORE");
            return;
        }

        try
        {
            bool ok = _service.RestoreLatest(_cfgDir, ConfigFile);
            if (ok)
                Reload();
            _notifications.Show(ok ? "client.cfg RESTORED FROM THE LAST BACKUP" : "NO BACKUP YET");
        }
        catch (GameRunningException)
        {
            _notifications.Show("RUST IS RUNNING • CLOSE THE GAME FIRST", 4500);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _notifications.Show("COULD NOT RESTORE client.cfg", 4500);
        }
    }
}
