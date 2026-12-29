namespace SCRAPX.Services;

public enum ConnectResult { Started, InvalidAddress, SteamNotFound }

/// <summary>
/// Подключение к серверу и копирование адреса. Подключение выполняется только через Steam (ссылка steam://connect/):
/// SCRAPX не запускает игру сам, не трогает её процесс и файлы.
/// </summary>
public interface IServerConnector
{
    ConnectResult Connect(string address);

    bool CopyAddress(string address);
}

public interface IUrlLauncher
{
    /// <summary>Открывает ссылку в программе по умолчанию. Бросает исключение, если открыть нечем.</summary>
    void Open(string url);
}

public interface IClipboardService
{
    void SetText(string text);
}
