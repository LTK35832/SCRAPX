using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Кнопка привязки аккаунта (Twitch / Kick / Steam) в шапке вкладки DROPS.</summary>
public sealed class AccountViewModel : ObservableObject
{
    private AccountLink _link;
    private bool _isBusy;

    public AccountViewModel(AccountLink link, ICommand command)
    {
        _link = link ?? throw new ArgumentNullException(nameof(link));
        Command = command ?? throw new ArgumentNullException(nameof(command));
    }

    public AccountLink Link => _link;

    public ICommand Command { get; }

    public bool IsLinked => !string.IsNullOrEmpty(_link.UserName);

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
                OnPropertyChanged(nameof(StatusText));
        }
    }

    public string Title => _link.Kind switch
    {
        AccountKind.Twitch => "CONNECT TWITCH",
        AccountKind.Kick => "CONNECT KICK",
        _ => "STEAM ACCOUNT",
    };

    public string StatusText =>
        IsBusy ? "WAITING FOR BROWSER..."
        : IsLinked ? $"LINKED: {_link.UserName}"
        : _link.Kind == AccountKind.Steam ? "OPEN LINKING PAGE"
        : "NOT LINKED";

    public void Update(AccountLink link)
    {
        _link = link ?? throw new ArgumentNullException(nameof(link));
        OnPropertyChanged(nameof(Link));
        OnPropertyChanged(nameof(IsLinked));
        OnPropertyChanged(nameof(StatusText));
    }
}
