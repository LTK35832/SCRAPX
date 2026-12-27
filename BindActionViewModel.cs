using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Кнопка-действие в нижней панели. IsCurrent: действие уже назначено на выбранную клавишу.</summary>
public sealed class BindActionViewModel : ObservableObject
{
    private bool _isCurrent;

    public BindActionViewModel(BindAction action)
    {
        Action = action ?? throw new ArgumentNullException(nameof(action));
    }

    public BindAction Action { get; }

    public string Name => Action.Name;

    public bool IsCurrent
    {
        get => _isCurrent;
        set => SetProperty(ref _isCurrent, value);
    }
}

public sealed record BindActionGroup(string Category, IReadOnlyList<BindActionViewModel> Actions);
