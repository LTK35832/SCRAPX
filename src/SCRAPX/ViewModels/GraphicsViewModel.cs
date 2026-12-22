using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Services;

namespace SCRAPX.ViewModels;

/// <summary>
/// Вкладка GRAPHICS. На этом этапе работает ТОЛЬКО с демонстрационными данными внутри SCRAPX:
/// игровые файлы и процесс RUST не затрагиваются.
/// </summary>
public sealed class GraphicsViewModel : ObservableObject
{
    private readonly INotificationService _notifications;
    private ProfileItemViewModel _selectedProfile;
    private bool _isModified;
    private bool _suppressTracking;

    public GraphicsViewModel(IGraphicsProfileProvider provider, INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        if (provider.Profiles.Count == 0)
        {
            throw new InvalidOperationException("At least one graphics profile is required.");
        }

        Settings = provider.Settings.Select(s => new GraphicsSettingViewModel(s)).ToList();
        Profiles = provider.Profiles.Select(p => new ProfileItemViewModel(p)).ToList();

        foreach (var setting in Settings)
        {
            setting.PropertyChanged += OnSettingPropertyChanged;
        }

        _selectedProfile = Profiles.FirstOrDefault(p => p.Id == provider.DefaultProfileId) ?? Profiles[0];
        _selectedProfile.IsSelected = true;
        ApplyProfileValues(_selectedProfile);

        SelectProfileCommand = new RelayCommand(p => SelectProfile(p as ProfileItemViewModel));
        ResetCommand = new RelayCommand(Reset);
        ApplyCommand = new RelayCommand(Apply);
        ImportCommand = new RelayCommand(() => _notifications.Show("IMPORT .CFG IS NOT AVAILABLE YET • DEMO DATA ONLY"));
        ExportCommand = new RelayCommand(() => _notifications.Show("EXPORT .CFG IS NOT AVAILABLE YET • DEMO DATA ONLY"));
        ProPresetsCommand = new RelayCommand(() => _notifications.Show("PRO PRESETS ARE NOT AVAILABLE YET"));
    }

    public IReadOnlyList<GraphicsSettingViewModel> Settings { get; }

    public IReadOnlyList<ProfileItemViewModel> Profiles { get; }

    public ProfileItemViewModel SelectedProfile => _selectedProfile;

    /// <summary>true, если значения на слайдерах отличаются от выбранного профиля.</summary>
    public bool IsModified => _isModified;

    public string ProfileStatusText =>
        $"CURRENT PROFILE: {_selectedProfile.Name} ({(_isModified ? "MODIFIED" : "OPTIMIZED")})";

    public ICommand SelectProfileCommand { get; }

    public ICommand ResetCommand { get; }

    public ICommand ApplyCommand { get; }

    public ICommand ImportCommand { get; }

    public ICommand ExportCommand { get; }

    public ICommand ProPresetsCommand { get; }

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
        ApplyProfileValues(profile);
    }

    private void Reset()
    {
        ApplyProfileValues(_selectedProfile);
        _notifications.Show($"VALUES RESET TO {_selectedProfile.Name} PRESET • DEMO DATA");
    }

    private void Apply()
        => _notifications.Show("DEMO SETTINGS APPLIED • NOTHING WAS WRITTEN TO RUST");

    private void ApplyProfileValues(ProfileItemViewModel profile)
    {
        _suppressTracking = true;
        try
        {
            foreach (var setting in Settings)
            {
                setting.Value = profile.Profile.GetValue(setting.Id, setting.Minimum);
            }
        }
        finally
        {
            _suppressTracking = false;
        }

        UpdateModified();
    }

    private void OnSettingPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!_suppressTracking && e.PropertyName == nameof(GraphicsSettingViewModel.Value))
        {
            UpdateModified();
        }
    }

    private void UpdateModified()
    {
        var profile = _selectedProfile.Profile;
        var modified = Settings.Any(s => Math.Abs(s.Value - profile.GetValue(s.Id, s.Value)) > 1e-9);

        if (_isModified != modified)
        {
            _isModified = modified;
            OnPropertyChanged(nameof(IsModified));
        }

        // Текст зависит и от профиля, поэтому обновляется всегда.
        OnPropertyChanged(nameof(ProfileStatusText));
    }
}
