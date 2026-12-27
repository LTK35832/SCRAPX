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

    public string Description => Action.Description;

    /// <summary>Подсказка при наведении: имя, команда игры и описание.</summary>
    public string Tooltip => string.IsNullOrEmpty(Action.Description)
        ? $"{Action.Name}\n{Action.Command}"
        : $"{Action.Name}\n{Action.Command}\n\n{Action.Description}";

    public bool IsCurrent
    {
        get => _isCurrent;
        set => SetProperty(ref _isCurrent, value);
    }
}

public sealed record BindActionGroup(string Category, IReadOnlyList<BindActionViewModel> Actions);
