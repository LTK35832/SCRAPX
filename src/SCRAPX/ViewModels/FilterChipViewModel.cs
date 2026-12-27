using SCRAPX.Infrastructure;

namespace SCRAPX.ViewModels;

/// <summary>Кнопка-фильтр (например «TRIO»). Значение хранится как объект, чтобы группа не зависела от типа фильтра.</summary>
public sealed class FilterChipViewModel : ObservableObject
{
    private bool _isSelected;

    public FilterChipViewModel(string label, object value)
    {
        Label = label;
        Value = value;
    }

    public string Label { get; }

    public object Value { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

/// <summary>
/// Группа кнопок-фильтров. Ничего не выбрано = фильтр не применяется. Можно выбрать несколько вариантов.
/// При <see cref="IsSingleChoice"/> выбран может быть только один вариант.
/// </summary>
public sealed class FilterGroupViewModel
{
    private bool _updating;

    public FilterGroupViewModel(string title, IEnumerable<FilterChipViewModel> chips, bool isSingleChoice, Action changed)
    {
        Title = title;
        IsSingleChoice = isSingleChoice;
        Chips = chips.ToList();
        foreach (FilterChipViewModel chip in Chips)
        {
            chip.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(FilterChipViewModel.IsSelected) || _updating)
                    return;
                if (IsSingleChoice && chip.IsSelected)
                {
                    _updating = true;
                    foreach (FilterChipViewModel other in Chips.Where(c => !ReferenceEquals(c, chip)))
                        other.IsSelected = false;
                    _updating = false;
                }
                changed();
            };
        }
    }

    public string Title { get; }

    public bool IsSingleChoice { get; }

    public IReadOnlyList<FilterChipViewModel> Chips { get; }

    public IReadOnlyList<T> Selected<T>() => Chips.Where(c => c.IsSelected).Select(c => (T)c.Value).ToList();

    public void Clear()
    {
        _updating = true;
        foreach (FilterChipViewModel c in Chips)
            c.IsSelected = false;
        _updating = false;
    }
}
