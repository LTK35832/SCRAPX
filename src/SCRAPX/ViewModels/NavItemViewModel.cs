using SCRAPX.Infrastructure;

namespace SCRAPX.ViewModels;

/// <summary>
/// Пункт бокового меню. Раздел создаётся лениво, только при первом открытии.
/// Раздел без фабрики считается заглушкой («THIS SECTION IS UNDER DEVELOPMENT»).
/// </summary>
public sealed class NavItemViewModel : ObservableObject
{
    private readonly Func<object>? _sectionFactory;
    private object? _section;
    private bool _isActive;

    public NavItemViewModel(string id, string title, string iconKey, Func<object>? sectionFactory = null)
    {
        Id = id;
        Title = title;
        IconKey = iconKey;
        _sectionFactory = sectionFactory;
    }

    public string Id { get; }

    public string Title { get; }

    /// <summary>Ключ ресурса-иконки из Themes/Icons.xaml. Иконки заменяются без правки кода.</summary>
    public string IconKey { get; }

    public bool IsImplemented => _sectionFactory is not null;

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public object? GetSection() => _section ??= _sectionFactory?.Invoke();
}
