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
}

/// <summary>
/// Описание одной графической настройки (неизменяемая модель).
/// ВАЖНО: диапазоны и значения на этом этапе демонстрационные и не являются проверенными настройками RUST.
/// </summary>
public sealed record GraphicsSetting(
    string Id,
    string Name,
    string Description,
    double Min,
    double Max,
    double Step,
    ImpactLevel Impact,
    ValueFormat Format);
