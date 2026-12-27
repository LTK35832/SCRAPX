using System.Reflection;

namespace SCRAPX.Infrastructure;

/// <summary>Сведения о приложении. Версия берётся из SCRAPX.csproj (свойство Version).</summary>
public static class AppInfo
{
    public static string Version { get; } =
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";

    /// <summary>Стадия разработки. До выпуска 1.0 программа считается бета-версией; снять метку — только по решению владельца проекта.</summary>
    public const string Stage = "BETA";

    public static string DisplayVersion => "v" + Version + " " + Stage;
}
