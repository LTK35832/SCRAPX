namespace SCRAPX.Infrastructure;

/// <summary>Папки данных SCRAPX. Игровые папки RUST и Steam здесь не используются.</summary>
public static class AppPaths
{
    public static string DataDir { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SCRAPX");
}
