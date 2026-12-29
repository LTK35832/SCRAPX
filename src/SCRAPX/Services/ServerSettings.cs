using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SCRAPX.Services;

/// <summary>Ключи источников данных о серверах. Хранятся только на этом компьютере.</summary>
public interface IServerSettings
{
    /// <summary>Бесплатный ключ Steam Web API (32 символа) или null.</summary>
    string? SteamKey { get; }

    /// <summary>Токен платной подписки BattleMetrics или null.</summary>
    string? BattleMetricsToken { get; }

    void SetSteamKey(string? key);

    void SetBattleMetricsToken(string? token);
}

public static class ServerSettingsValidation
{
    private static readonly Regex SteamKeyPattern = new(@"^[0-9A-Fa-f]{32}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    private static readonly Regex TokenPattern = new(@"^[A-Za-z0-9._\-~+/=]{16,4096}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsValidSteamKey(string? key) => key is not null && SteamKeyPattern.IsMatch(key);

    public static bool IsValidToken(string? token) => token is not null && TokenPattern.IsMatch(token);

    /// <summary>Хвост ключа для показа: сам ключ в интерфейсе не выводится.</summary>
    public static string Mask(string? secret) => string.IsNullOrEmpty(secret) ? "" : "..." + secret[^Math.Min(4, secret.Length)..];
}

/// <summary>
/// Файл настроек %APPDATA%\SCRAPX\server_settings.json. Ключи лежат в нём открытым текстом (шифрование Windows здесь не используется),
/// поэтому ключи Steam и токен BattleMetrics должны быть личными, и их можно в любой момент отозвать на сайтах сервисов.
/// </summary>
public sealed class ServerSettingsStore : IServerSettings
{
    private sealed record Payload(string? SteamKey, string? BattleMetricsToken);

    private readonly string _path;
    private string? _steamKey;
    private string? _token;

    public ServerSettingsStore(string path)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        try
        {
            if (File.Exists(_path) && JsonSerializer.Deserialize<Payload>(File.ReadAllText(_path)) is { } p)
            {
                _steamKey = ServerSettingsValidation.IsValidSteamKey(p.SteamKey) ? p.SteamKey : null;
                _token = ServerSettingsValidation.IsValidToken(p.BattleMetricsToken) ? p.BattleMetricsToken : null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _steamKey = null;
            _token = null;
        }
    }

    public string? SteamKey => _steamKey;

    public string? BattleMetricsToken => _token;

    public void SetSteamKey(string? key)
    {
        _steamKey = string.IsNullOrWhiteSpace(key) ? null : key.Trim();
        Save();
    }

    public void SetBattleMetricsToken(string? token)
    {
        _token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        Save();
    }

    private void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(new Payload(_steamKey, _token)));
            File.Move(tmp, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Не удалось записать: ключ действует до закрытия программы.
        }
    }
}
