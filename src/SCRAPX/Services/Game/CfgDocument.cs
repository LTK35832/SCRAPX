using System.Text;

namespace SCRAPX.Services.Game;

/// <summary>
/// Текст cfg-файла Rust. Меняет только строки с нужными командами, остальные строки, порядок и
/// переносы строк сохраняет как есть. Формат строки: <c>command "value"</c>.
/// </summary>
public sealed class CfgDocument
{
    private readonly List<string> _lines;
    private readonly string _newLine;
    private readonly bool _endsWithNewLine;

    private CfgDocument(List<string> lines, string newLine, bool endsWithNewLine)
    {
        _lines = lines;
        _newLine = newLine;
        _endsWithNewLine = endsWithNewLine;
    }

    public static CfgDocument Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string newLine = text.Contains("\r\n") ? "\r\n" : text.Contains('\n') ? "\n" : Environment.NewLine;
        bool endsWithNewLine = text.EndsWith('\n');
        string body = endsWithNewLine ? text[..^(newLine.Length)] : text;
        var lines = text.Length == 0
            ? new List<string>()
            : body.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).ToList();
        return new CfgDocument(lines, newLine, endsWithNewLine || text.Length == 0);
    }

    /// <summary>Значение команды или null, если строки нет. Если команда повторяется, берётся последняя (так читает игра).</summary>
    public string? Get(string command)
    {
        for (int i = _lines.Count - 1; i >= 0; i--)
        {
            if (TryParseLine(_lines[i], out string name, out string value, out _) && Same(name, command))
                return value;
        }
        return null;
    }

    /// <summary>Меняет значение команды (все её строки) или добавляет строку в конец. Возвращает true, если файл изменился.</summary>
    public bool Set(string command, string value)
    {
        if (string.IsNullOrWhiteSpace(command) || command.Any(char.IsWhiteSpace) || command.Contains('"'))
            throw new ArgumentException("Invalid command name.", nameof(command));
        if (value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            throw new ArgumentException("Invalid value.", nameof(value));

        bool found = false, changed = false;
        for (int i = 0; i < _lines.Count; i++)
        {
            if (TryParseLine(_lines[i], out string name, out string old, out bool quoted) && Same(name, command))
            {
                found = true;
                if (old != value)
                {
                    _lines[i] = Format(name, value, quoted);
                    changed = true;
                }
            }
        }
        if (!found)
        {
            _lines.Add(Format(command, value, quoted: true));
            changed = true;
        }
        return changed;
    }

    /// <summary>Удаляет все строки команды (игра вернёт своё значение по умолчанию). Возвращает true, если файл изменился.</summary>
    public bool Remove(string command)
    {
        if (string.IsNullOrWhiteSpace(command) || command.Any(char.IsWhiteSpace) || command.Contains('"'))
            throw new ArgumentException("Invalid command name.", nameof(command));
        return _lines.RemoveAll(l => TryParseLine(l, out string name, out _, out _) && Same(name, command)) > 0;
    }

    public override string ToString()
    {
        string text = string.Join(_newLine, _lines);
        return _endsWithNewLine && _lines.Count > 0 ? text + _newLine : text;
    }

    private static string Format(string name, string value, bool quoted) => quoted ? $"{name} \"{value}\"" : $"{name} {value}";

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool TryParseLine(string line, out string name, out string value, out bool quoted)
    {
        name = value = "";
        quoted = false;
        string t = line.Trim();
        if (t.Length == 0 || t.StartsWith("//") || t.StartsWith('#'))
            return false;
        int space = t.IndexOfAny(new[] { ' ', '\t' });
        if (space <= 0)
            return false;
        name = t[..space];
        string rest = t[(space + 1)..].Trim();
        if (rest.Length >= 2 && rest[0] == '"' && rest.EndsWith('"'))
        {
            quoted = true;
            value = rest[1..^1];
        }
        else
        {
            value = rest;
        }
        return true;
    }
}
