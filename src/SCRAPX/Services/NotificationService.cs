using SCRAPX.Infrastructure;

namespace SCRAPX.Services;

/// <summary>
/// Показывает уведомление и скрывает его через заданное время.
/// Таймер живёт только пока уведомление на экране: в простое никаких фоновых задач нет.
/// </summary>
public sealed class NotificationService : ObservableObject, INotificationService
{
    private CancellationTokenSource? _cts;
    private string _message = string.Empty;
    private bool _isVisible;

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    public async void Show(string message, int durationMs = 2600)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        var cts = _cts = new CancellationTokenSource();

        Message = message;
        IsVisible = true;

        try
        {
            // Продолжение вернётся в UI-поток (контекст синхронизации WPF).
            await Task.Delay(durationMs, cts.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        if (!cts.IsCancellationRequested)
        {
            IsVisible = false;
        }
    }
}
