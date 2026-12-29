namespace SCRAPX.Models;

/// <summary>Влияние настройки на производительность (отображается индикатором).</summary>
public enum ImpactLevel
{
    Low,
    Medium,
    High,
}

/// <summary>Как показывать значение рядом со слайдером.</summary>
public enum ValueFormat
{
    /// <summary>«4 / 6»: значение и максимум.</summary>
    OutOfMax,

    /// <summary>«1500m»: значение в метрах.</summary>
    Meters,

    /// <summary>«0.85»: просто число.</summary>
    Plain,
}

/// <summary>Один вариант выбора (переключатель или список): что писать в cfg и что показывать.</summary>
public sealed record GraphicsOption(string CfgValue, string Label);

/// <summary>
/// Описание одной настройки графики. <see cref="Command"/> — имя команды в client.cfg.
/// Если задан <see cref="Options"/>, слайдер двигается по вариантам (значение = номер варианта).
/// </summary>
public sealed record GraphicsSetting(
    string Id,
    string Name,
    string Description,
    double Min,
    double Max,
    double Step,
    ImpactLevel Impact,
    ValueFormat Format,
    string? Command = null,
    string Section = "",
    IReadOnlyList<GraphicsOption>? Options = null,
    string Load = "",
    string Note = "");
