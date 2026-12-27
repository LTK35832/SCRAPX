namespace SCRAPX.Models;

public enum BindInputKind
{
    Keyboard,
    Mouse,
}

/// <summary>
/// Клавиша клавиатуры или кнопка мыши на схеме. X, Y, Width, Height в условных единицах (клавиша = 1×1)
/// для клавиатуры, для мыши в пикселях схемы. <see cref="Id"/> это имя клавиши в командах bind игры.
/// </summary>
public sealed record BindInput(
    string Id,
    string Label,
    BindInputKind Kind,
    double X,
    double Y,
    double Width,
    double Height,
    string? Shape = null);

/// <summary>Действие игры, которое можно повесить на клавишу.</summary>
public sealed record BindAction(string Id, string Name, string Category, string Command, string Description = "");
