using System.Windows;
using SCRAPX.ViewModels;

namespace SCRAPX.Views;

/// <summary>Окно только для управления своим состоянием. Логика приложения находится во ViewModel.</summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        StateChanged += (_, _) => UpdateMaximizedState();
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void OnMaximizeRestore(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
            SystemCommands.RestoreWindow(this);
        else
            SystemCommands.MaximizeWindow(this);
    }

    private void OnClose(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    // В развёрнутом состоянии окно с WindowChrome выходит за край экрана на толщину рамки: компенсируем отступом.
    private void UpdateMaximizedState()
    {
        bool maximized = WindowState == WindowState.Maximized;
        WindowRoot.Margin = maximized ? new Thickness(SystemParameters.WindowResizeBorderThickness.Left + 1) : new Thickness(0);
        MaxIcon.Data = (System.Windows.Media.Geometry)FindResource(maximized ? "Icon.Win.Restore" : "Icon.Win.Maximize");
        MaxButton.ToolTip = maximized ? "Restore" : "Maximize";
    }
}
