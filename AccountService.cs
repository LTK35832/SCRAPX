using System.Diagnostics;
using SCRAPX.Models;
using SCRAPX.Services.Browser;

namespace SCRAPX.Services;

/// <summary>
/// Вход в Twitch и Kick через обычный браузер пользователя (Brave, Chrome или Edge) с отдельным профилем SCRAPX.
/// Логин и пароль SCRAPX не видит и не хранит: вход делает сам пользователь на сайте.
/// </summary>
public sealed class AccountService : IAccountService
{
    public const string FacepunchLinkUrl = "https://twitch.facepunch.com/";

    private readonly IBrowserLocator _locator;
    private readonly string _dataDir;
    private readonly string[] _extraArgs;

    public AccountService(IBrowserLocator locator, string dataDir, IEnumerable<string>? extraBrowserArgs = null)
    {
        _locator = locator ?? throw new ArgumentNullException(nameof(locator));
        _dataDir = dataDir ?? throw new ArgumentNullException(nameof(dataDir));
        _extraArgs = extraBrowserArgs?.ToArray() ?? Array.Empty<string>();
    }

    public async Task<AccountLink> CheckAsync(AccountKind kind, CancellationToken ct = default)
    {
        if (kind == AccountKind.Steam)
            return new AccountLink(kind, null);

        string profile = ProfileDir(kind);
        if (!Directory.Exists(profile))
            return new AccountLink(kind, null);

        BrowserInfo browser = FirstBrowser();
        IReadOnlyList<BrowserCookie> cookies =
            await ChromiumCookieReader.ReadAsync(browser.Path, profile, _extraArgs, ct).ConfigureAwait(false);
        return new AccountLink(kind, UserFromCookies(kind, cookies));
    }

    public async Task<AccountLink> LoginAsync(AccountKind kind, CancellationToken ct = default)
    {
        BrowserInfo browser = FirstBrowser();
        // Steam привязывается через Facepunch: там нужен вход в Twitch, поэтому используем профиль Twitch.
        AccountKind profileKind = kind == AccountKind.Steam ? AccountKind.Twitch : kind;
        string url = kind switch
        {
            AccountKind.Twitch => "https://www.twitch.tv/login",
            AccountKind.Kick => "https://kick.com/",
            _ => FacepunchLinkUrl,
        };

        string profile = ProfileDir(profileKind);
        Directory.CreateDirectory(profile);

        // Обычное окно браузера: без отладочного порта и без управления, чтобы сайты принимали вход.
        var psi = new ProcessStartInfo(browser.Path) { UseShellExecute = false };
        foreach (string a in new[]
        {
            $"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check",
            "--window-size=1100,760", url,
        })
            psi.ArgumentList.Add(a);
        foreach (string a in _extraArgs)
            psi.ArgumentList.Add(a);

        using Process process = Process.Start(psi) ?? throw new InvalidOperationException("The browser did not start.");
        try
        {
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            ChromiumCookieReader.Stop(process);
            throw;
        }

        return await CheckAsync(kind, ct).ConfigureAwait(false);
    }

    /// <summary>Определяет аккаунт по cookie. Имена cookie получены из прежней версии сборщика.</summary>
    internal static string? UserFromCookies(AccountKind kind, IEnumerable<BrowserCookie> cookies)
    {
        var list = cookies.ToList();
        switch (kind)
        {
            case AccountKind.Twitch:
                bool twitchAuth = list.Any(c => c.Domain.EndsWith("twitch.tv", StringComparison.OrdinalIgnoreCase) && c.Name == "auth-token");
                if (!twitchAuth)
                    return null;
                string? login = list.FirstOrDefault(c => c.Domain.EndsWith("twitch.tv", StringComparison.OrdinalIgnoreCase) && c.Name == "login")?.Value;
                return string.IsNullOrWhiteSpace(login) ? "Twitch" : login;
            case AccountKind.Kick:
                bool kickAuth = list.Any(c => c.Domain.EndsWith("kick.com", StringComparison.OrdinalIgnoreCase) && c.Name == "session_token");
                return kickAuth ? "Kick" : null;
            default:
                return null;
        }
    }

    private string ProfileDir(AccountKind kind) => Path.Combine(_dataDir, "Browser", $"profile_{kind.ToString().ToLowerInvariant()}");

    private BrowserInfo FirstBrowser()
    {
        IReadOnlyList<BrowserInfo> found = _locator.Find();
        if (found.Count == 0)
            throw new BrowserNotFoundException();
        return found[0];
    }
}
