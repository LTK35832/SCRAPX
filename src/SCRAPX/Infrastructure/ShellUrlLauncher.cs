using System.Diagnostics;
using System.Windows;
using SCRAPX.Services;

namespace SCRAPX.Infrastructure;

/// <summary>Открывает ссылку через оболочку Windows (для steam:// это запускает Steam).</summary>
public sealed class ShellUrlLauncher : IUrlLauncher
{
    public void Open(string url)
    {
        using Process? p = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}

public sealed class WpfClipboardService : IClipboardService
{
    public void SetText(string text) => Clipboard.SetText(text);
}
