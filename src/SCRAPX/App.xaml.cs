using System.IO;
using System.Windows;
using System.Windows.Threading;
using SCRAPX.Infrastructure;
using SCRAPX.Services;
using SCRAPX.Services.Game;
using SCRAPX.Services.Browser;
using SCRAPX.ViewModels;
using SCRAPX.Views;

namespace SCRAPX;

public partial class App : Application
{
    public App()
    {
        // Ловит и ошибки загрузки XAML до запуска окна: иначе программа закрылась бы молча.
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ReportCrash(e.ExceptionObject as Exception);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // Простая ручная сборка зависимостей: для текущего размера проекта DI-контейнер не нужен.
        var notifications = new NotificationService();
        var profiles = new GraphicsCatalog();
        var drops = new DemoDropsProvider();
        var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"SCRAPX/{AppInfo.Version}");
        var serverSettings = new ServerSettingsStore(Path.Combine(AppPaths.DataDir, "server_settings.json"));
        var onlineHistory = new OnlineHistoryStore(Path.Combine(AppPaths.DataDir, "history.json"));
        var servers = new CachingServerListProvider(
            new SwitchingServerListProvider(
                serverSettings,
                new BattleMetricsServerListProvider(http, null, () => serverSettings.BattleMetricsToken),
                new SteamServerListProvider(http, serverSettings, onlineHistory)),
            new ServerListCache(Path.Combine(AppPaths.DataDir, "servers_cache.json")));
        var favorites = new FavoritesStore(Path.Combine(AppPaths.DataDir, "favorites.json"));
        var connector = new SteamServerConnector(new ShellUrlLauncher(), new WpfClipboardService());
        var bindings = new DemoBindingsProvider();
        var accounts = new AccountService(new BrowserLocator(), AppPaths.DataDir);
        var main = new MainViewModel(
            notifications,
            () => new GraphicsViewModel(profiles, notifications, new GameConfigService(new GameRunningProbe(), AppPaths.DataDir), GameConfigService.FindCfgDirectory),
            () => new OptimizationViewModel(new GameConfigService(new GameRunningProbe(), AppPaths.DataDir), GameConfigService.FindCfgDirectory, notifications),
            () => new DropsViewModel(drops, accounts, notifications),
            () => new BindsViewModel(bindings, notifications),
            () => new ServersViewModel(servers, notifications, connector, null, favorites, new IcmpPingService(), serverSettings),
            () => new TweaksViewModel(new GameConfigService(new GameRunningProbe(), AppPaths.DataDir), GameConfigService.FindCfgDirectory, notifications));

        new MainWindow(main).Show();
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ReportCrash(e.Exception);
        e.Handled = true;
    }

    private static void ReportCrash(Exception? exception)
    {
        string? logPath = null;
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SCRAPX");
            Directory.CreateDirectory(dir);
            logPath = Path.Combine(dir, "crash.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:u}] {exception}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        MessageBox.Show(
            $"SCRAPX encountered an unexpected error.\n\n{exception?.Message}" + (logPath is null ? "" : $"\n\nDetails: {logPath}"),
            "SCRAPX", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
