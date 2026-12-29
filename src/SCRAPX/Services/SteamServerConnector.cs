using System.ComponentModel;
using System.Text.RegularExpressions;

namespace SCRAPX.Services;

public sealed class SteamServerConnector : IServerConnector
{
    // Только «хост:порт»: буквы, цифры, точки и дефисы. Ничего другого в ссылку не попадает.
    private static readonly Regex AddressPattern = new(@"^[A-Za-z0-9.\-]{1,253}:\d{1,5}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    private readonly IUrlLauncher _launcher;
    private readonly IClipboardService _clipboard;

    public SteamServerConnector(IUrlLauncher launcher, IClipboardService clipboard)
    {
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
    }

    public static bool IsValidAddress(string? address)
    {
        if (string.IsNullOrEmpty(address) || !AddressPattern.IsMatch(address))
            return false;
        int port = int.Parse(address[(address.LastIndexOf(':') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
        return port is >= 1 and <= 65535;
    }

    public ConnectResult Connect(string address)
    {
        if (!IsValidAddress(address))
            return ConnectResult.InvalidAddress;
        try
        {
            _launcher.Open("steam://connect/" + address);
            return ConnectResult.Started;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return ConnectResult.SteamNotFound;
        }
    }

    public bool CopyAddress(string address)
    {
        if (!IsValidAddress(address))
            return false;
        try
        {
            _clipboard.SetText(address);
            return true;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException)
        {
            return false;
        }
    }
}
