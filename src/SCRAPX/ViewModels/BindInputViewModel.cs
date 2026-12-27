using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Клавиша или кнопка мыши на схеме: положение, подпись, назначенное действие, выделение.</summary>
public sealed class BindInputViewModel : ObservableObject
{
    /// <summary>Размер одной клавиши клавиатуры в пикселях схемы.</summary>
    public const double Unit = 54;

    private BindAction? _action;
    private bool _isSelected;

    public BindInputViewModel(BindInput input)
    {
        Input = input ?? throw new ArgumentNullException(nameof(input));
    }

    public BindInput Input { get; }

    public string Id => Input.Id;

    public string Label => Input.Label;

    public string? Shape => Input.Shape;

    private bool IsKeyboard => Input.Kind == BindInputKind.Keyboard;

    public double Left => IsKeyboard ? Input.X * Unit : Input.X;

    public double Top => IsKeyboard ? Input.Y * Unit : Input.Y;

    public double Width => IsKeyboard ? Input.Width * Unit - 4 : Input.Width;

    public double Height => IsKeyboard ? Input.Height * Unit - 4 : Input.Height;

    public BindAction? Action
    {
        get => _action;
        set
        {
            if (SetProperty(ref _action, value))
            {
                OnPropertyChanged(nameof(ActionName));
                OnPropertyChanged(nameof(IsBound));
            }
        }
    }

    public string ActionName => _action?.Name ?? "";

    public bool IsBound => _action is not null;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
