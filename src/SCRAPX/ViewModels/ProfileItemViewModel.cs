using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Кнопка профиля (POTATO, LOW, BALANCED, COMPETITIVE, ULTRA).</summary>
public sealed class ProfileItemViewModel : ObservableObject
{
    private bool _isSelected;

    public ProfileItemViewModel(GraphicsProfile profile)
    {
        Profile = profile ?? throw new ArgumentNullException(nameof(profile));
    }

    public GraphicsProfile Profile { get; }

    public string Id => Profile.Id;

    public string Name => Profile.DisplayName;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
