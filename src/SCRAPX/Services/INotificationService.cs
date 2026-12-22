using System.ComponentModel;

namespace SCRAPX.Services;

/// <summary>Короткие уведомления внутри окна SCRAPX (без системных окон и фоновых таймеров).</summary>
public interface INotificationService : INotifyPropertyChanged
{
    string Message { get; }

    bool IsVisible { get; }

    void Show(string message, int durationMs = 2600);
}
