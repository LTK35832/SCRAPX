namespace SCRAPX.Services.Browser;

public sealed record BrowserInfo(string Name, string Path);

public interface IBrowserLocator
{
    /// <summary>Установленные Chromium-браузеры в порядке предпочтения. Пустой список, если ничего не найдено.</summary>
    IReadOnlyList<BrowserInfo> Find();
}

public sealed class BrowserNotFoundException : Exception
{
    public BrowserNotFoundException()
        : base("Brave, Google Chrome or Microsoft Edge was not found.") { }
}

/// <summary>Ищет Brave, Chrome и Edge в стандартных папках Windows. Ничего не читает из самих браузеров.</summary>
public sealed class BrowserLocator : IBrowserLocator
{
    private static readonly (string Name, string RelativePath)[] Candidates =
    {
        ("brave", @"BraveSoftware\Brave-Browser\Application\brave.exe"),
        ("chrome", @"Google\Chrome\Application\chrome.exe"),
        ("msedge", @"Microsoft\Edge\Application\msedge.exe"),
    };

    public IReadOnlyList<BrowserInfo> Find()
    {
        string?[] bases =
        {
            Environment.GetEnvironmentVariable("ProgramFiles"),
            Environment.GetEnvironmentVariable("ProgramFiles(x86)"),
            Environment.GetEnvironmentVariable("LOCALAPPDATA"),
        };

        var found = new List<BrowserInfo>();
        foreach (var (name, rel) in Candidates)
        {
            foreach (var b in bases)
            {
                if (string.IsNullOrEmpty(b))
                    continue;
                string path = Path.Combine(b, rel);
                if (File.Exists(path))
                {
                    found.Add(new BrowserInfo(name, path));
                    break;
                }
            }
        }
        return found;
    }
}
