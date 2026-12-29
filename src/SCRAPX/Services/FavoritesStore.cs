using System.IO;
using System.Text.Json;

namespace SCRAPX.Services;

public interface IFavoritesStore
{
    IReadOnlyList<string> Ids { get; }

    bool IsFavorite(string id);

    void Set(string id, bool favorite);
}

/// <summary>Избранные серверы: список id в %APPDATA%\SCRAPX\favorites.json. Хранится только на этом компьютере.</summary>
public sealed class FavoritesStore : IFavoritesStore
{
    private readonly string _path;
    private readonly HashSet<string> _ids = new();

    public FavoritesStore(string path)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        try
        {
            if (File.Exists(_path) && JsonSerializer.Deserialize<List<string>>(File.ReadAllText(_path)) is { } list)
            {
                foreach (string id in list.Where(i => !string.IsNullOrEmpty(i) && IsValidId(i)))
                    _ids.Add(id);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _ids.Clear();
        }
    }

    /// <summary>Ключ избранного: адрес "ip:порт" (Steam) или числовой id (BattleMetrics).</summary>
    public static bool IsValidId(string id)
        => id.Length is > 0 and <= 260 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or ':' or '-');

    public IReadOnlyList<string> Ids => _ids.OrderBy(i => i, StringComparer.Ordinal).ToList();

    public bool IsFavorite(string id) => _ids.Contains(id);

    public void Set(string id, bool favorite)
    {
        if (string.IsNullOrEmpty(id) || !IsValidId(id) || !(favorite ? _ids.Add(id) : _ids.Remove(id)))
            return;
        try
        {
            string? dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Ids));
            File.Move(tmp, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Не удалось сохранить: избранное останется до закрытия программы.
        }
    }
}
