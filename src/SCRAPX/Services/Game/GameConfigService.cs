using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace SCRAPX.Services.Game;

public sealed record ConfigApplyResult(int Changed, int Unchanged, string? BackupPath);

public sealed class GameRunningException : Exception
{
    public GameRunningException() : base("Rust is running. Close the game before saving settings.") { }
}

public sealed class CfgFolderNotFoundException : Exception
{
    public CfgFolderNotFoundException() : base("Rust cfg folder was not found.") { }
}

/// <summary>Проверяет, запущена ли игра, только по списку имён процессов. Память и дескрипторы процесса не открываются.</summary>
public interface IGameRunningProbe
{
    bool IsRustRunning();
}

public sealed class GameRunningProbe : IGameRunningProbe
{
    private static readonly string[] Names = { "RustClient", "Rust" };

    public bool IsRustRunning()
    {
        foreach (string name in Names)
        {
            Process[] list = Process.GetProcessesByName(name);
            try
            {
                if (list.Length > 0)
                    return true;
            }
            finally
            {
                foreach (Process p in list)
                    p.Dispose();
            }
        }
        return false;
    }
}

/// <summary>
/// Ищет папку cfg игры (только чтение реестра Steam и libraryfolders.vdf), правит один cfg-файл
/// и хранит резервные копии в папке данных SCRAPX, а не в папке игры.
/// </summary>
public sealed class GameConfigService
{
    private readonly IGameRunningProbe _probe;
    private readonly string _backupDir;

    public GameConfigService(IGameRunningProbe probe, string dataDir)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
        _backupDir = Path.Combine(dataDir ?? throw new ArgumentNullException(nameof(dataDir)), "Backups");
    }

    /// <summary>Папка cfg игры в библиотеках Steam или null.</summary>
    public static string? FindCfgDirectory()
    {
        foreach (string library in SteamLibraries())
        {
            string cfg = Path.Combine(library, "steamapps", "common", "Rust", "cfg");
            if (Directory.Exists(cfg))
                return cfg;
        }
        return null;
    }

    public static IEnumerable<string> SteamLibraries()
    {
        string? steam = null;
        if (OperatingSystem.IsWindows())
        {
            try
            {
                steam = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
            {
            }
        }
        if (string.IsNullOrEmpty(steam))
            yield break;

        steam = steam.Replace('/', Path.DirectorySeparatorChar);
        yield return steam;

        string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf))
            yield break;
        foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
            yield return m.Groups[1].Value.Replace(@"\\", @"\");
    }

    /// <summary>Читает значения команд из файла. Для несуществующего файла возвращает пустой набор.</summary>
    public static IReadOnlyDictionary<string, string> Read(string cfgDir, string fileName, IEnumerable<string> commands)
    {
        string path = Path.Combine(cfgDir, fileName);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path))
            return result;
        CfgDocument doc = CfgDocument.Parse(File.ReadAllText(path));
        foreach (string c in commands)
        {
            if (doc.Get(c) is { } v)
                result[c] = v;
        }
        return result;
    }

    /// <summary>
    /// Применяет значения к файлу: создаёт резервную копию, меняет только указанные команды (значение null удаляет строку команды).
    /// Если игра запущена, ничего не пишет (игра перезаписывает cfg при выходе).
    /// </summary>
    public ConfigApplyResult Apply(string cfgDir, string fileName, IReadOnlyDictionary<string, string?> values)
    {
        if (!Directory.Exists(cfgDir))
            throw new CfgFolderNotFoundException();
        if (_probe.IsRustRunning())
            throw new GameRunningException();

        string path = Path.Combine(cfgDir, fileName);
        string original = File.Exists(path) ? File.ReadAllText(path) : "";
        CfgDocument doc = CfgDocument.Parse(original);

        int changed = 0, unchanged = 0;
        foreach (var (command, value) in values)
        {
            if ((value is null ? doc.Remove(command) : doc.Set(command, value))) changed++; else unchanged++;
        }
        if (changed == 0)
            return new ConfigApplyResult(0, unchanged, null);

        string? backup = null;
        if (File.Exists(path))
        {
            Directory.CreateDirectory(_backupDir);
            backup = Path.Combine(_backupDir, $"{Path.GetFileNameWithoutExtension(fileName)}_{DateTime.Now:yyyyMMdd_HHmmss_fff}{Path.GetExtension(fileName)}");
            File.Copy(path, backup, overwrite: false);
        }
        File.WriteAllText(path, doc.ToString(), new UTF8Encoding(false));
        return new ConfigApplyResult(changed, unchanged, backup);
    }

    /// <summary>Возвращает файл к последней резервной копии. Возвращает false, если копий нет.</summary>
    public bool RestoreLatest(string cfgDir, string fileName)
    {
        if (_probe.IsRustRunning())
            throw new GameRunningException();
        if (!Directory.Exists(_backupDir))
            return false;

        string stem = Path.GetFileNameWithoutExtension(fileName);
        string? latest = Directory.GetFiles(_backupDir, $"{stem}_*{Path.GetExtension(fileName)}")
            .OrderByDescending(f => f, StringComparer.Ordinal).FirstOrDefault();
        if (latest is null)
            return false;
        File.Copy(latest, Path.Combine(cfgDir, fileName), overwrite: true);
        return true;
    }
}
