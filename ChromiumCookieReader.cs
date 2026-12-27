using System.Diagnostics;
using System.Net.Http;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace SCRAPX.Services.Browser;

public sealed record BrowserCookie(string Domain, string Name, string Value);

/// <summary>
/// Читает cookie профиля SCRAPX: запускает браузер без окна (headless) с отладочным портом на 127.0.0.1,
/// спрашивает cookie через DevTools и сразу закрывает его. Касается только собственного профиля SCRAPX.
/// Игровой процесс, Steam и античит здесь не затрагиваются.
/// </summary>
public static class ChromiumCookieReader
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(2) };

    public static async Task<IReadOnlyList<BrowserCookie>> ReadAsync(
        string browserPath, string profileDir, IEnumerable<string>? extraArgs, CancellationToken ct)
    {
        Directory.CreateDirectory(profileDir);
        int port = FreePort();

        var psi = new ProcessStartInfo(browserPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string a in new[]
        {
            $"--remote-debugging-port={port}", "--remote-debugging-address=127.0.0.1",
            $"--user-data-dir={profileDir}", "--headless=new", "--no-first-run",
            "--no-default-browser-check", "--disable-gpu", "about:blank",
        })
            psi.ArgumentList.Add(a);
        if (extraArgs is not null)
            foreach (string a in extraArgs)
                psi.ArgumentList.Add(a);

        using Process process = Process.Start(psi) ?? throw new InvalidOperationException("The browser did not start.");
        try
        {
            string wsUrl = await WaitForDebuggerUrlAsync(port, process, ct).ConfigureAwait(false);
            using var cdp = new CdpConnection();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            await cdp.ConnectAsync(new Uri(wsUrl), timeout.Token).ConfigureAwait(false);
            JsonElement result = await cdp.SendAsync("Storage.getCookies", null, timeout.Token).ConfigureAwait(false);

            var cookies = new List<BrowserCookie>();
            if (result.ValueKind == JsonValueKind.Object && result.TryGetProperty("cookies", out JsonElement arr))
            {
                foreach (JsonElement c in arr.EnumerateArray())
                {
                    cookies.Add(new BrowserCookie(
                        c.GetProperty("domain").GetString() ?? "",
                        c.GetProperty("name").GetString() ?? "",
                        c.GetProperty("value").GetString() ?? ""));
                }
            }
            return cookies;
        }
        finally
        {
            Stop(process);
        }
    }

    private static async Task<string> WaitForDebuggerUrlAsync(int port, Process process, CancellationToken ct)
    {
        for (int i = 0; i < 60; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (process.HasExited)
                throw new InvalidOperationException("The browser exited before it was ready.");
            try
            {
                string json = await Http.GetStringAsync($"http://127.0.0.1:{port}/json/version", ct).ConfigureAwait(false);
                using JsonDocument doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("webSocketDebuggerUrl", out JsonElement ws) && ws.GetString() is { } url)
                    return url;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested) { }
            await Task.Delay(500, ct).ConfigureAwait(false);
        }
        throw new TimeoutException("The browser did not respond on its debugging port.");
    }

    internal static void Stop(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try { return ((IPEndPoint)listener.LocalEndpoint).Port; }
        finally { listener.Stop(); }
    }
}
