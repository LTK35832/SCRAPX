using System.Net.NetworkInformation;

namespace SCRAPX.Services;

public interface IPingService
{
    /// <summary>Задержка в мс или null, если сервер не ответил (многие серверы блокируют ICMP).</summary>
    Task<int?> PingAsync(string address, CancellationToken cancellationToken);
}

/// <summary>Один ICMP-запрос по нажатию кнопки. Фоновых проверок нет.</summary>
public sealed class IcmpPingService : IPingService
{
    public async Task<int?> PingAsync(string address, CancellationToken cancellationToken)
    {
        if (!SteamServerConnector.IsValidAddress(address))
            return null;
        string host = address[..address.LastIndexOf(':')];
        try
        {
            using var ping = new Ping();
            PingReply reply = await ping.SendPingAsync(host, 2000).WaitAsync(cancellationToken).ConfigureAwait(false);
            return reply.Status == IPStatus.Success ? (int)Math.Min(reply.RoundtripTime, 9999) : null;
        }
        catch (Exception ex) when (ex is PingException or InvalidOperationException or System.Net.Sockets.SocketException)
        {
            return null;
        }
    }
}
