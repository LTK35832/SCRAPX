using System.Windows.Input;
using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Кнопка привязки аккаунта (Twitch / Kick / Steam) в шапке вкладки DROPS.</summary>
public sealed class AccountViewModel : ObservableObject
{
    public AccountViewModel(AccountLink link, ICommand command)
    {
        Link = link ?? throw new ArgumentNullException(nameof(link));
        Command = command ?? throw new ArgumentNullException(nameof(command));
    }

    public AccountLink Link { get; }

    public ICommand Command { get; }

    public bool IsLinked => !string.IsNullOrEmpty(Link.UserName);

    public string Title => Link.Kind switch
    {
        AccountKind.Twitch => "CONNECT TWITCH",
        AccountKind.Kick => "CONNECT KICK",
        _ => "STEAM ACCOUNT",
    };

    public string StatusText => IsLinked ? $"LINKED: {Link.UserName}" : "NOT LINKED";
}
