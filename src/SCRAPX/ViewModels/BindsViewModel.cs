using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;
using SCRAPX.Services;

namespace SCRAPX.ViewModels;

/// <summary>
/// Вкладка BINDS: схема клавиатуры и мыши, выбор клавиши и действия.
/// Этап 1: данные демонстрационные, keys.cfg игры не читается и не изменяется.
/// </summary>
public sealed class BindsViewModel : ObservableObject
{
    private readonly IBindingsProvider _provider;
    private readonly INotificationService _notifications;
    private readonly Dictionary<string, BindAction> _actionsById;
    private BindInputViewModel? _selected;
    private bool _isModified;

    public BindsViewModel(IBindingsProvider provider, INotificationService notifications)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        _actionsById = provider.Actions.ToDictionary(a => a.Id);
        Keyboard = provider.Keyboard.Select(k => new BindInputViewModel(k)).ToList();
        Mouse = provider.Mouse.Select(k => new BindInputViewModel(k)).ToList();
        ActionGroups = provider.Actions
            .GroupBy(a => a.Category)
            .Select(g => new BindActionGroup(g.Key, g.Select(a => new BindActionViewModel(a)).ToList()))
            .ToList();

        SelectCommand = new RelayCommand(p => Select(p as BindInputViewModel));
        AssignCommand = new RelayCommand(p => Assign(p as BindActionViewModel));
        ClearCommand = new RelayCommand(_ => Clear(), _ => _selected?.IsBound == true);
        ResetCommand = new RelayCommand(Reset);
        ApplyCommand = new RelayCommand(() => _notifications.Show("DEMO BINDS APPLIED • NOTHING WAS WRITTEN TO RUST"));
        ImportCommand = new RelayCommand(() => _notifications.Show("IMPORT keys.cfg IS NOT AVAILABLE YET • DEMO DATA ONLY"));

        LoadDefaults();
    }

    public IReadOnlyList<BindInputViewModel> Keyboard { get; }

    public IReadOnlyList<BindInputViewModel> Mouse { get; }

    public IReadOnlyList<BindActionGroup> ActionGroups { get; }

    public ICommand SelectCommand { get; }

    public ICommand AssignCommand { get; }

    public ICommand ClearCommand { get; }

    public ICommand ResetCommand { get; }

    public ICommand ApplyCommand { get; }

    public ICommand ImportCommand { get; }

    public BindInputViewModel? Selected => _selected;

    public bool HasSelection => _selected is not null;

    public string SelectedTitle => _selected is null ? "NO KEY SELECTED" : $"SELECTED: {_selected.Label}";

    public string SelectedHint => _selected is null
        ? "CLICK A KEY OR A MOUSE BUTTON ABOVE, THEN PICK AN ACTION"
        : _selected.IsBound ? $"CURRENT ACTION: {_selected.ActionName} • {_selected.Action!.Command}" : "NOT BOUND • PICK AN ACTION BELOW";

    /// <summary>Описание назначенного на выбранную клавишу действия (пусто, если ничего не назначено).</summary>
    public string SelectedDescription => _selected?.Action?.Description ?? "";

    public bool IsModified => _isModified;

    public int BoundCount => Keyboard.Concat(Mouse).Count(k => k.IsBound);

    public string SummaryText => $"{BoundCount} INPUTS BOUND" + (_isModified ? " • MODIFIED" : "");

    /// <summary>Назначение для проверки и будущей записи в конфиг: имя клавиши → команда игры.</summary>
    public IReadOnlyDictionary<string, string> CurrentBindings =>
        Keyboard.Concat(Mouse).Where(k => k.IsBound).ToDictionary(k => k.Id, k => k.Action!.Command);

    private void Select(BindInputViewModel? input)
    {
        if (input is null)
            return;
        if (_selected is not null)
            _selected.IsSelected = false;
        _selected = input;
        input.IsSelected = true;
        RefreshSelection();
    }

    private void Assign(BindActionViewModel? action)
    {
        if (action is null)
            return;
        if (_selected is null)
        {
            _notifications.Show("SELECT A KEY OR A MOUSE BUTTON FIRST");
            return;
        }

        // Повторный выбор того же действия снимает бинд.
        _selected.Action = _selected.Action?.Id == action.Action.Id ? null : action.Action;
        MarkModified();
        RefreshSelection();
    }

    private void Clear()
    {
        if (_selected is null)
            return;
        _selected.Action = null;
        MarkModified();
        RefreshSelection();
    }

    private void Reset()
    {
        LoadDefaults();
        _notifications.Show("BINDS RESET TO DEFAULTS • DEMO DATA");
    }

    private void LoadDefaults()
    {
        foreach (BindInputViewModel k in Keyboard.Concat(Mouse))
            k.Action = _provider.DefaultBindings.TryGetValue(k.Id, out string? id) && _actionsById.TryGetValue(id, out BindAction? a) ? a : null;
        _isModified = false;
        RefreshSelection();
    }

    private void MarkModified()
    {
        _isModified = true;
    }

    private void RefreshSelection()
    {
        foreach (BindActionViewModel a in ActionGroups.SelectMany(g => g.Actions))
            a.IsCurrent = _selected?.Action?.Id == a.Action.Id;

        OnPropertyChanged(nameof(Selected));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectedTitle));
        OnPropertyChanged(nameof(SelectedHint));
        OnPropertyChanged(nameof(SelectedDescription));
        OnPropertyChanged(nameof(IsModified));
        OnPropertyChanged(nameof(BoundCount));
        OnPropertyChanged(nameof(SummaryText));
        (ClearCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
