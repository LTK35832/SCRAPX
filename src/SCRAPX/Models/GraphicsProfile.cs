namespace SCRAPX.Models;

/// <summary>
/// Профиль графики: набор значений по идентификаторам настроек.
/// Структура позволяет позже добавить пользовательские профили.
/// </summary>
public sealed record GraphicsProfile(
    string Id,
    string DisplayName,
    IReadOnlyDictionary<string, double> Values)
{
    /// <summary>Значение настройки или <paramref name="fallback"/>, если профиль её не задаёт.</summary>
    public double GetValue(string settingId, double fallback)
        => Values.TryGetValue(settingId, out var value) ? value : fallback;
}
