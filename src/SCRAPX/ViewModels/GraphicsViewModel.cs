using System.IO;
using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Services;
using SCRAPX.Services.Game;

namespace SCRAPX.ViewModels;

/// <summary>
/// Вкладка GRAPHICS: настройки графики Rust (как в меню игры) и готовые профили.
/// Значения читаются из client.cfg и пишутся обратно перед запуском игры: резервная копия вне папки игры,
/// запись отклоняется, пока игра запущена. Профиль меняет только те настройки, которые он задаёт.
/// </summary>
public sealed class GraphicsViewModel : ObservableObject
{
    public const string ConfigFile = "client.cfg";

    private readonly INotificationService _notifications;
    private readonly GameConfigService? _service;
    private readonly Func<string?> _findCfgDir;
    private readonly Dictionary<string, double> _baseline = new();
    private string? _cfgDir;
    private bool _cfgRead;
    private ProfileItemViewModel? _selectedProfile;
    private bool _isModified;
    private bool _suppressTracking;

    public GraphicsViewModel(IGraphicsProfileProvider provider, INotificationService notifications, GameConfigService? service = null, Func<string?>? findCfgDir = null)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _service = service;
        _findCfgDir = findCfgDir ?? (() => null);

        if (provider.Profiles.Count == 0)
        {
            throw new InvalidOperationException("At least one graphics profile is required.");
        }

        Settings = provider.Settings.Select(s => new GraphicsSettingViewModel(s)).ToList();
        Profiles = provider.Profiles.Select(p => new ProfileItemViewModel(p)).ToList();

        string section = "";
        foreach (var setting in Settings)
        {
            if (setting.Setting.Section != section)
            {
                section = setting.Setting.Section;
                setting.SectionHeader = section;
            }
            setting.PropertyChanged += OnSettingPropertyChanged;
        }

        SelectProfileCommand = new RelayCommand(p => SelectProfile(p as ProfileItemViewModel));
        ResetCommand = new RelayCommand(Reset);
        ApplyCommand = new RelayCommand(Apply);
        ReloadCommand = new RelayCommand(() => { LoadFromCfg(); _notifications.Show(_cfgRead ? "VALUES LOADED FROM client.cfg" : "RUST FOLDER NOT FOUND • SHOWING DEFAULT POSITIONS"); });
        ImportCommand = new RelayCommand(() => _notifications.Show("IMPORT .CFG IS NOT AVAILABLE YET"));
        ExportCommand = new RelayCommand(() => _notifications.Show("EXPORT .CFG IS NOT AVAILABLE YET"));
        ProPresetsCommand = new RelayCommand(() => _notifications.Show("PRO PRESETS ARE NOT AVAILABLE YET"));

        LoadFromCfg();
    }

    public IReadOnlyList<GraphicsSettingViewModel> Settings { get; }

    public IReadOnlyList<ProfileItemViewModel> Profiles { get; }

    /// <summary>Выбранный профиль или null, если показаны значения из client.cfg.</summary>
    public ProfileItemViewModel? SelectedProfile => _selectedProfile;

    /// <summary>true, если значения отличаются от сохранённых в client.cfg.</summary>
    public bool IsModified => _isModified;

    public bool IsGameFolderFound => _cfgDir is not null;

    public string Title => "GRAPHICS";

    public string ProfileStatusText
    {
        get
        {
            if (_selectedProfile is { } p)
                return $"PRESET: {p.Name} • {(_isModified ? "NOT SAVED" : "SAVED")}";
            if (!_cfgRead)
                return "RUST FOLDER NOT FOUND • DEFAULT POSITIONS";
            return _isModified ? "YOUR client.cfg • UNSAVED CHANGES" : "YOUR client.cfg • SAVED";
        }
    }

    public string FooterText => _cfgDir is null
        ? "RUST CFG FOLDER NOT FOUND • INSTALL RUST VIA STEAM OR START STEAM ONCE"
        : "SETTINGS ARE WRITTEN TO client.cfg • A BACKUP IS MADE BEFORE EVERY SAVE • CLOSE THE GAME BEFORE SAVING";

    public string NoteText => "FPS IMPACT IS A ROUGH GUIDE FROM PLAYER GUIDES, NOT OUR OWN TESTS. PRESETS ARE STARTING POINTS AND CHANGE ONLY THE SETTINGS THEY LIST. RUST REWRITES client.cfg WHEN YOU QUIT.";

    public ICommand SelectProfileCommand { get; }

    public ICommand ResetCommand { get; }

    public ICommand ApplyCommand { get; }

    public ICommand ReloadCommand { get; }

    public ICommand ImportCommand { get; }

    public ICommand ExportCommand { get; }

    public ICommand ProPresetsCommand { get; }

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

    /// <summary>Читает значения из client.cfg. Если файла нет, ползунки стоят на начальных положениях.</summary>
    private void LoadFromCfg()
    {
        _cfgDir = SafeFind();
        IReadOnlyDictionary<string, string>? values = null;
        _cfgRead = false;
        if (_cfgDir is not null)
        {
            try
            {
                values = GameConfigService.Read(_cfgDir, ConfigFile, Settings.Select(s => s.Command));
                _cfgRead = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                values = null;
            }
        }

        _suppressTracking = true;
        try
        {
            foreach (var s in Settings)
            {
                bool found = values is not null && values.TryGetValue(s.Command, out string? raw) && s.TrySetFromCfg(raw);
                s.MissingInCfg = _cfgRead && !found;
            }
        }
        finally
        {
            _suppressTracking = false;
        }

        _baseline.Clear();
        foreach (var s in Settings)
            _baseline[s.Id] = s.Value;
        if (_selectedProfile is not null)
        {
            _selectedProfile.IsSelected = false;
            _selectedProfile = null;
            OnPropertyChanged(nameof(SelectedProfile));
        }
        OnPropertyChanged(nameof(IsGameFolderFound));
        OnPropertyChanged(nameof(FooterText));
        UpdateModified();
    }

    private void SelectProfile(ProfileItemViewModel? profile)
    {
        if (profile is null)
        {
            return;
        }

        foreach (var item in Profiles)
        {
            item.IsSelected = ReferenceEquals(item, profile);
        }

        _selectedProfile = profile;
        OnPropertyChanged(nameof(SelectedProfile));

        _suppressTracking = true;
        try
        {
            foreach (var setting in Settings)
            {
                if (profile.Profile.Values.TryGetValue(setting.Id, out double v))
                    setting.Value = v;
            }
        }
        finally
        {
            _suppressTracking = false;
        }

        UpdateModified();
    }

    /// <summary>Возвращает значения к сохранённым в client.cfg.</summary>
    private void Reset()
    {
        _suppressTracking = true;
        try
        {
            foreach (var setting in Settings)
                setting.Value = _baseline[setting.Id];
        }
        finally
        {
            _suppressTracking = false;
        }

        foreach (var item in Profiles)
            item.IsSelected = false;
        _selectedProfile = null;
        OnPropertyChanged(nameof(SelectedProfile));
        UpdateModified();
        _notifications.Show("VALUES RESET TO WHAT IS SAVED IN client.cfg");
    }

    /// <summary>Записывает в client.cfg только изменённые настройки.</summary>
    private void Apply()
    {
        if (_service is null)
        {
            _notifications.Show("SAVING IS NOT AVAILABLE");
            return;
        }

        _cfgDir ??= SafeFind();
        if (_cfgDir is null)
        {
            _notifications.Show("RUST FOLDER NOT FOUND • NOTHING WAS SAVED");
            return;
        }

        var changed = Settings.Where(s => Math.Abs(s.Value - _baseline[s.Id]) > 1e-9)
            .ToDictionary(s => s.Command, s => (string?)s.CfgValue);
        if (changed.Count == 0)
        {
            _notifications.Show("NOTHING TO SAVE • NO CHANGES");
            return;
        }

        try
        {
            _service.Apply(_cfgDir, ConfigFile, changed);
            foreach (var s in Settings)
                _baseline[s.Id] = s.Value;
            UpdateModified();
            _notifications.Show($"SAVED {changed.Count} SETTINGS TO client.cfg • BACKUP CREATED • START RUST TO USE THEM", 4500);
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

    private void OnSettingPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!_suppressTracking && e.PropertyName == nameof(GraphicsSettingViewModel.Value))
        {
            // Ручное изменение: значения уже не равны выбранному профилю.
            if (_selectedProfile is not null)
            {
                _selectedProfile.IsSelected = false;
                _selectedProfile = null;
                OnPropertyChanged(nameof(SelectedProfile));
            }
            UpdateModified();
        }
    }

    private void UpdateModified()
    {
        var modified = Settings.Any(s => _baseline.TryGetValue(s.Id, out double b) && Math.Abs(s.Value - b) > 1e-9);

        if (_isModified != modified)
        {
            _isModified = modified;
            OnPropertyChanged(nameof(IsModified));
        }

        OnPropertyChanged(nameof(ProfileStatusText));
    }
}
