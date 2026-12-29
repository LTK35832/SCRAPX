using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Services;

namespace SCRAPX.ViewModels;

/// <summary>
/// Главная ViewModel: навигация, подписи верхней и нижней панелей.
/// Новый раздел добавляется одним пунктом в <see cref="NavItems"/> с фабрикой его ViewModel
/// и одним DataTemplate (ViewModel → View) в MainWindow.xaml.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    public const string UnderDevelopmentMessage = "THIS SECTION IS UNDER DEVELOPMENT";

    private NavItemViewModel? _activeItem;
    private object? _currentSection;

    public MainViewModel(INotificationService notifications, Func<GraphicsViewModel> graphicsFactory, Func<OptimizationViewModel> optimizationFactory, Func<DropsViewModel> dropsFactory, Func<BindsViewModel> bindsFactory, Func<ServersViewModel> serversFactory, Func<TweaksViewModel> tweaksFactory)
    {
        Notification = notifications ?? throw new ArgumentNullException(nameof(notifications));
        ArgumentNullException.ThrowIfNull(graphicsFactory);
        ArgumentNullException.ThrowIfNull(optimizationFactory);
        ArgumentNullException.ThrowIfNull(dropsFactory);
        ArgumentNullException.ThrowIfNull(bindsFactory);
        ArgumentNullException.ThrowIfNull(serversFactory);
        ArgumentNullException.ThrowIfNull(tweaksFactory);

        NavItems = new List<NavItemViewModel>
        {
            new("graphics", "GRAPHICS", "Icon.Graphics", () => graphicsFactory()),
            new("optimization", "OPTIMIZATION", "Icon.Optimization", () => optimizationFactory()),
            new("binds", "BINDS", "Icon.Binds", () => bindsFactory()),
            new("drops", "DROPS", "Icon.Drops", () => dropsFactory()),
            new("raid", "RAID CALC", "Icon.RaidCalc"),
            new("tweaks", "TWEAKS", "Icon.Tweaks", () => tweaksFactory()),
            new("info", "INFO", "Icon.Info"),
            new("sites", "SITES", "Icon.Sites"),
            new("servers", "SERVERS", "Icon.Servers", () => serversFactory()),
            new("stats", "STATS", "Icon.Stats"),
        };

        SelectNavCommand = new RelayCommand(p => SelectNav(p as NavItemViewModel));
        ShowStubCommand = new RelayCommand(() => Notification.Show(UnderDevelopmentMessage));

        SelectNav(NavItems[0]);
    }

    public INotificationService Notification { get; }

    public IReadOnlyList<NavItemViewModel> NavItems { get; }

    public object? CurrentSection
    {
        get => _currentSection;
        private set => SetProperty(ref _currentSection, value);
    }

    public ICommand SelectNavCommand { get; }

    /// <summary>Settings, Language, Theme: пока заглушки.</summary>
    public ICommand ShowStubCommand { get; }

    // Подписи панелей. Это демонстрационный режим: связи с игрой нет, и интерфейс этого не скрывает.
    public string ConnectionText => "DEMO MODE";

    public string ClientVersionText => $"CLIENT {AppInfo.DisplayVersion} • READY";

    public string VersionBadgeText => AppInfo.DisplayVersion;

    public string WindowTitle => $"SCRAPX {AppInfo.DisplayVersion}";

    public string StatusLeftText => "CLIENT STATUS: DEMO • NOT CONNECTED TO RUST";

    public string StatusCenterText => $"SCRAPX • {_activeItem?.Title ?? "HOME"} WORKSPACE";

    public string StatusRightText => "DEMO DATA";

    private void SelectNav(NavItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        if (!item.IsImplemented)
        {
            Notification.Show(UnderDevelopmentMessage);
            return;
        }

        if (ReferenceEquals(item, _activeItem))
        {
            return;
        }

        foreach (var nav in NavItems)
        {
            nav.IsActive = ReferenceEquals(nav, item);
        }

        _activeItem = item;
        CurrentSection = item.GetSection();
        OnPropertyChanged(nameof(StatusCenterText));
    }
}
