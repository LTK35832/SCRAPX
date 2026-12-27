using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>Привязка и проверка аккаунтов для вкладки DROPS.</summary>
public interface IAccountService
{
    /// <summary>Проверяет вход в аккаунт по cookie профиля SCRAPX. Для Steam проверки нет.</summary>
    Task<AccountLink> CheckAsync(AccountKind kind, CancellationToken ct = default);

    /// <summary>
    /// Открывает обычное окно браузера для входа и ждёт, пока пользователь его закроет, затем проверяет вход.
    /// Для Steam открывает страницу привязки аккаунта на сайте Facepunch.
    /// </summary>
    Task<AccountLink> LoginAsync(AccountKind kind, CancellationToken ct = default);
}
