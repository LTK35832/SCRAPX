using SCRAPX.Infrastructure;

namespace SCRAPX.ViewModels;

/// <summary>
/// Один твик: переключатель, который записывает одну консольную команду в client.cfg.
/// Включённое состояние пишет <see cref="OnValue"/>, выключенное: <see cref="OffValue"/> (значение игры по умолчанию).
/// </summary>
public sealed class TweakViewModel : ObservableObject
{
    private bool _isOn;
    private readonly Action? _changed;

    public TweakViewModel(string title, string description, string command, string onValue, string? offValue, bool isVerified, Action? changed = null)
    {
        Title = title;
        Description = description;
        Command = command;
        OnValue = onValue;
        OffValue = offValue;
        IsVerified = isVerified;
        _changed = changed;
    }

    public string Title { get; }

    public string Description { get; }

    public string Command { get; }

    public string OnValue { get; }

    /// <summary>Значение при выключении. null: строка команды удаляется из cfg, игра использует своё значение по умолчанию.</summary>
    public string? OffValue { get; }

    /// <summary>false: команда взята из сообщества и ещё не проверена на этой версии игры. Это честно показывается в интерфейсе.</summary>
    public bool IsVerified { get; }

    public string CommandText => IsOn ? $"{Command} {OnValue}" : OffValue is null ? $"{Command} (GAME DEFAULT)" : $"{Command} {OffValue}";

    public string VerifiedText => IsVerified ? "" : "UNVERIFIED • COMMAND TAKEN FROM THE COMMUNITY, NOT YET TESTED ON THIS GAME VERSION";

    public bool IsOn
    {
        get => _isOn;
        set
        {
            if (SetProperty(ref _isOn, value))
            {
                OnPropertyChanged(nameof(CommandText));
                _changed?.Invoke();
            }
        }
    }

    /// <summary>Выставляет состояние без пометки «изменено» (загрузка из файла).</summary>
    public void Load(bool isOn)
    {
        _isOn = isOn;
        WasOn = isOn;
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(CommandText));
    }

    /// <summary>true, если в cfg сейчас стоит наше включённое значение (после загрузки или сохранения). Только такие строки удаляются при выключении.</summary>
    public bool WasOn { get; private set; }

    /// <summary>Нужно ли что-то писать в cfg: включённое пишется всегда, выключенное с «значением по умолчанию» только если мы его раньше включали.</summary>
    public bool NeedsWrite => IsOn || OffValue is not null || WasOn;

    public void Commit() => WasOn = IsOn;

    public string? Value => IsOn ? OnValue : OffValue;
}
