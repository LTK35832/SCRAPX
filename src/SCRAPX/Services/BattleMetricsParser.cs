using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Разбор ответов BattleMetrics (JSON:API). Поля игры Rust в документации BattleMetrics не описаны,
/// поэтому группа, рейты, цикл вайпа и вайп BP берутся из данных сервера, а при их отсутствии определяются по названию (приблизительно).
/// </summary>
public static class BattleMetricsParser
{
    /// <summary>Метка «дата вайпа неизвестна».</summary>
    public static readonly DateTimeOffset UnknownWipe = DateTimeOffset.UnixEpoch;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);
    private const RegexOptions Opts = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    private static readonly Regex GroupWord = new(@"\b(solo|duo|trio|quad)s?\b", Opts, RegexTimeout);
    private static readonly Regex GroupMax = new(@"\b(?:max|limit)\s*(?:team|group|of)?\s*(\d)\b|\b(\d)\s*(?:max|man|stack)\b", Opts, RegexTimeout);
    private static readonly Regex RateWord = new(@"\b(\d{1,4})\s*x\b|\bx\s*(\d{1,4})\b", Opts, RegexTimeout);
    private static readonly Regex BattlefieldWord = new(@"battle\s*field|\bbf\b", Opts, RegexTimeout);
    private static readonly Regex NoBpWipe = new(@"\bno\s*bps?\s*wipes?\b|\bkeep\s*bps?\b|\bbps?\s*(?:never|not)\s*wipe", Opts, RegexTimeout);
    private static readonly Regex BpWipe = new(@"\bbps?\s*wipes?\b|\bwipes?\s*bps?\b|\bfull\s*wipe\b", Opts, RegexTimeout);
    private static readonly Regex ModdedWord = new(@"\b(?:modded|oxide|umod|carbon|kits?|shop|plugins?|skins?\s*box)\b", Opts, RegexTimeout);
    private static readonly Regex WeeklyWord = new(@"\b(?:weekly|bi-?weekly)\b", Opts, RegexTimeout);
    private static readonly Regex MonthlyWord = new(@"\bmonthly\b", Opts, RegexTimeout);

    public static (IReadOnlyList<ServerInfo> Servers, string? NextUrl) ParsePage(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;
        var list = new List<ServerInfo>();
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out JsonElement data) && data.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in data.EnumerateArray())
            {
                ServerInfo? s = ParseServer(item);
                if (s is not null)
                    list.Add(s);
            }
        }

        string? next = null;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("links", out JsonElement links) && links.ValueKind == JsonValueKind.Object
            && links.TryGetProperty("next", out JsonElement n) && n.ValueKind == JsonValueKind.String)
            next = n.GetString();
        return (list, next);
    }

    public static ServerInfo? ParseServer(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return null;
        string? id = item.TryGetProperty("id", out JsonElement idEl) ? idEl.ValueKind == JsonValueKind.String ? idEl.GetString() : idEl.ToString() : null;
        if (string.IsNullOrEmpty(id) || !id.All(char.IsDigit))
            return null;
        if (!item.TryGetProperty("attributes", out JsonElement attrs) || attrs.ValueKind != JsonValueKind.Object)
            return null;

        string name = GetString(attrs, "name") ?? "";
        int players = GetInt(attrs, "players");
        int maxPlayers = Math.Max(GetInt(attrs, "maxPlayers"), players);
        string? ip = GetString(attrs, "ip");
        int port = GetInt(attrs, "port");
        string address = !string.IsNullOrEmpty(ip) && port is > 0 and <= 65535 ? $"{ip}:{port}" : "";
        string? country = GetString(attrs, "country");

        JsonElement details = default;
        bool hasDetails = attrs.TryGetProperty("details", out details) && details.ValueKind == JsonValueKind.Object;

        DateTimeOffset lastWipe = hasDetails ? GetDate(details, "rust_last_wipe") ?? UnknownWipe : UnknownWipe;
        DateTimeOffset? nextWipe = hasDetails ? GetDate(details, "rust_next_wipe") : null;

        double? groupLimit = hasDetails ? FindNumber(details, "groupLimit") : null;
        double? gather = hasDetails ? FindNumber(details, "gather") ?? FindNumber(details, "rates") : null;
        string? rustType = hasDetails ? GetString(details, "rust_type") : null;
        bool official = hasDetails && details.TryGetProperty("official", out JsonElement off) && off.ValueKind == JsonValueKind.True;
        bool kits = hasDetails && FindString(details, "kits") is { } k && !k.Equals("none", StringComparison.OrdinalIgnoreCase) && !k.Equals("no kits", StringComparison.OrdinalIgnoreCase);

        WipeCycle cycle = DetectCycle(name, lastWipe, nextWipe);
        string? description = hasDetails ? Clean(FindString(details, "rust_description") ?? FindString(details, "description"), 400) : null;
        string? website = hasDetails ? Clean(FindString(details, "rust_url") ?? FindString(details, "url"), 200) : null;
        string? map = hasDetails ? Clean(FindString(details, "map"), 80) : null;
        bool pve = hasDetails && FindBool(details, "pve");
        bool premium = hasDetails && (FindBool(details, "rust_premium") || FindBool(details, "premium"));
        return new ServerInfo(
            id, name, players, maxPlayers, lastWipe,
            RegionFromCountry(country),
            DetectGroup(groupLimit, name),
            DetectModded(rustType, official, kits, name),
            DetectRate(gather, name),
            cycle,
            DetectBlueprintWipe(name, cycle),
            Array.Empty<int>(),
            address,
            nextWipe, description, website, map, pve, premium, official);
    }

    public static GroupLimit DetectGroup(double? limit, string title)
    {
        if (limit is { } l)
            return GroupFromNumber((int)Math.Round(l));
        try
        {
            Match w = GroupWord.Match(title);
            if (w.Success)
                return w.Groups[1].Value.ToLowerInvariant() switch { "solo" => GroupLimit.Solo, "duo" => GroupLimit.Duo, "trio" => GroupLimit.Trio, _ => GroupLimit.Quad };
            Match m = GroupMax.Match(title);
            if (m.Success && int.TryParse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, out int n))
                return GroupFromNumber(n);
        }
        catch (RegexMatchTimeoutException) { }
        return GroupLimit.Unlimited;
    }

    private static GroupLimit GroupFromNumber(int n) => n switch { 1 => GroupLimit.Solo, 2 => GroupLimit.Duo, 3 => GroupLimit.Trio, 4 => GroupLimit.Quad, _ => GroupLimit.Unlimited };

    public static ServerRate DetectRate(double? gather, string title)
    {
        try
        {
            if (BattlefieldWord.IsMatch(title))
                return ServerRate.Battlefield;
        }
        catch (RegexMatchTimeoutException) { }

        double? r = gather;
        if (r is null or <= 0)
        {
            try
            {
                Match m = RateWord.Match(title);
                if (m.Success && double.TryParse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out double v))
                    r = v;
            }
            catch (RegexMatchTimeoutException) { }
        }
        return r switch
        {
            null => ServerRate.Vanilla,
            <= 1.5 => ServerRate.Vanilla,
            <= 2.5 => ServerRate.X2,
            <= 3.5 => ServerRate.X3,
            <= 5.5 => ServerRate.X5,
            <= 10.5 => ServerRate.X10,
            _ => ServerRate.Battlefield,
        };
    }

    public static bool DetectModded(string? rustType, bool official, bool hasKits, string title)
    {
        if (official)
            return false;
        if (!string.IsNullOrEmpty(rustType) && rustType.Contains("modded", StringComparison.OrdinalIgnoreCase))
            return true;
        if (hasKits)
            return true;
        try
        {
            return ModdedWord.IsMatch(title);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    public static WipeCycle DetectCycle(string title, DateTimeOffset lastWipe, DateTimeOffset? nextWipe)
    {
        try
        {
            if (WeeklyWord.IsMatch(title))
                return WipeCycle.Weekly;
            if (MonthlyWord.IsMatch(title))
                return WipeCycle.Monthly;
        }
        catch (RegexMatchTimeoutException) { }
        if (nextWipe is { } next && lastWipe != UnknownWipe)
            return next - lastWipe <= TimeSpan.FromDays(9) ? WipeCycle.Weekly : WipeCycle.Monthly;
        return WipeCycle.Monthly;
    }

    public static bool DetectBlueprintWipe(string title, WipeCycle cycle)
    {
        try
        {
            if (NoBpWipe.IsMatch(title))
                return false;
            if (BpWipe.IsMatch(title))
                return true;
        }
        catch (RegexMatchTimeoutException) { }
        // Без явных указаний: месячные серверы обычно вайпают BP на форс-вайп, недельные нет.
        return cycle == WipeCycle.Monthly;
    }

    private static readonly HashSet<string> NorthAmerica = new(StringComparer.OrdinalIgnoreCase)
        { "US", "CA", "MX", "GT", "BZ", "SV", "HN", "NI", "CR", "PA", "CU", "DO", "JM", "PR", "HT", "BS", "BB", "TT" };

    private static readonly HashSet<string> SouthAmerica = new(StringComparer.OrdinalIgnoreCase)
        { "BR", "AR", "CL", "CO", "PE", "VE", "EC", "UY", "PY", "BO", "GY", "SR" };

    private static readonly HashSet<string> AsiaOceania = new(StringComparer.OrdinalIgnoreCase)
        { "CN", "JP", "KR", "KP", "IN", "ID", "TH", "VN", "PH", "MY", "SG", "TW", "HK", "MO", "PK", "BD", "LK", "NP", "MM", "KH", "LA", "MN",
          "KZ", "UZ", "AU", "NZ", "FJ", "PG", "AE", "SA", "QA", "KW", "OM", "BH", "IR", "IQ", "JO", "LB", "SY", "YE", "AF" };

    public static ServerRegion RegionFromCountry(string? country)
    {
        if (string.IsNullOrEmpty(country))
            return ServerRegion.EU;
        if (NorthAmerica.Contains(country)) return ServerRegion.NA;
        if (SouthAmerica.Contains(country)) return ServerRegion.SA;
        if (AsiaOceania.Contains(country)) return ServerRegion.Asia;
        return ServerRegion.EU;
    }

    /// <summary>Ответ истории онлайна: значения по времени. Если точек больше maxPoints, усредняются по корзинам.</summary>
    public static IReadOnlyList<int> ParseHistory(string json, int maxPoints = 28)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        var values = new List<double>();
        if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("data", out JsonElement data) && data.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement p in data.EnumerateArray())
            {
                if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("attributes", out JsonElement a) && a.ValueKind == JsonValueKind.Object
                    && a.TryGetProperty("value", out JsonElement v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out double d))
                    values.Add(Math.Max(0, d));
            }
        }
        if (values.Count <= maxPoints)
            return values.Select(v => (int)Math.Round(v)).ToList();

        var result = new List<int>(maxPoints);
        for (int b = 0; b < maxPoints; b++)
        {
            int from = b * values.Count / maxPoints;
            int to = Math.Max(from + 1, (b + 1) * values.Count / maxPoints);
            result.Add((int)Math.Round(values.Skip(from).Take(to - from).Average()));
        }
        return result;
    }

    // ---- вспомогательные методы чтения JSON ----

    private static string? GetString(JsonElement obj, string name)
        => obj.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int GetInt(JsonElement obj, string name)
        => obj.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : 0;

    private static DateTimeOffset? GetDate(JsonElement obj, string name)
        => GetString(obj, name) is { } s && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset d) ? d : null;

    /// <summary>Ищет число по имени свойства (без учёта регистра) в объекте и вложенных объектах, глубина до 3.</summary>
    public static double? FindNumber(JsonElement element, string name, int depth = 0)
    {
        if (element.ValueKind != JsonValueKind.Object || depth > 3)
            return null;
        foreach (JsonProperty p in element.EnumerateObject())
        {
            if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                if (p.Value.ValueKind == JsonValueKind.Number && p.Value.TryGetDouble(out double d))
                    return d;
                if (p.Value.ValueKind == JsonValueKind.String && double.TryParse(p.Value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double ds))
                    return ds;
            }
        }
        foreach (JsonProperty p in element.EnumerateObject())
        {
            if (p.Value.ValueKind == JsonValueKind.Object && FindNumber(p.Value, name, depth + 1) is { } found)
                return found;
        }
        return null;
    }

    /// <summary>Ищет логическое свойство по имени (без учёта регистра), глубина до 3. Нет свойства или не true: false.</summary>
    public static bool FindBool(JsonElement element, string name, int depth = 0)
    {
        if (element.ValueKind != JsonValueKind.Object || depth > 3)
            return false;
        foreach (JsonProperty p in element.EnumerateObject())
        {
            if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.True)
                return true;
        }
        foreach (JsonProperty p in element.EnumerateObject())
        {
            if (p.Value.ValueKind == JsonValueKind.Object && FindBool(p.Value, name, depth + 1))
                return true;
        }
        return false;
    }

    /// <summary>Текст из данных сервера для показа: пробелы схлопываются, управляющие символы убираются, длина ограничена.</summary>
    public static string? Clean(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var sb = new System.Text.StringBuilder(Math.Min(text.Length, maxLength));
        bool space = false;
        foreach (char ch in text)
        {
            if (char.IsControl(ch) || char.IsWhiteSpace(ch))
            {
                space = sb.Length > 0;
                continue;
            }
            if (space) { sb.Append(' '); space = false; }
            sb.Append(ch);
            if (sb.Length >= maxLength) { sb.Append("..."); break; }
        }
        return sb.Length == 0 ? null : sb.ToString();
    }

    public static string? FindString(JsonElement element, string name, int depth = 0)
    {
        if (element.ValueKind != JsonValueKind.Object || depth > 3)
            return null;
        foreach (JsonProperty p in element.EnumerateObject())
        {
            if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String)
                return p.Value.GetString();
        }
        foreach (JsonProperty p in element.EnumerateObject())
        {
            if (p.Value.ValueKind == JsonValueKind.Object && FindString(p.Value, name, depth + 1) is { } found)
                return found;
        }
        return null;
    }
}
