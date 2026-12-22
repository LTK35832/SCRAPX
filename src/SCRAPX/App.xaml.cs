using System.IO;
using System.Windows;
using System.Windows.Threading;
using SCRAPX.Services;
using SCRAPX.ViewModels;
using SCRAPX.Views;

namespace SCRAPX;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // Простая ручная сборка зависимостей: для текущего размера проекта DI-контейнер не нужен.
        var notifications = new NotificationService();
        var profiles = new DemoGraphicsProfileProvider();
        var main = new MainViewModel(notifications, () => new GraphicsViewModel(profiles, notifications));

        new MainWindow(main).Show();
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        string? logPath = null;
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SCRAPX");
            Directory.CreateDirectory(dir);
            logPath = Path.Combine(dir, "crash.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:u}] {e.Exception}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        MessageBox.Show(
            $"SCRAPX encountered an unexpected error.\n\n{e.Exception.Message}" + (logPath is null ? "" : $"\n\nDetails: {logPath}"),
            "SCRAPX", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
