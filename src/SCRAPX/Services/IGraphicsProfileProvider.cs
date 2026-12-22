using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Источник описаний настроек и профилей графики.
/// Сейчас реализован демонстрационными данными. Реальные игровые файлы не затрагиваются.
/// </summary>
public interface IGraphicsProfileProvider
{
    IReadOnlyList<GraphicsSetting> Settings { get; }

    IReadOnlyList<GraphicsProfile> Profiles { get; }

    string DefaultProfileId { get; }
}
