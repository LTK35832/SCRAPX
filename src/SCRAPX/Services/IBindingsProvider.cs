using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Источник схемы устройств, списка действий и биндов по умолчанию.
/// Сейчас реализован демонстрационными данными. Реальные keys.cfg игры не читаются и не изменяются.
/// </summary>
public interface IBindingsProvider
{
    IReadOnlyList<BindInput> Keyboard { get; }

    IReadOnlyList<BindInput> Mouse { get; }

    IReadOnlyList<BindAction> Actions { get; }

    /// <summary>Бинды по умолчанию: имя клавиши → идентификатор действия.</summary>
    IReadOnlyDictionary<string, string> DefaultBindings { get; }
}
