using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace WallyWombatsPublic_MVC.Models;

public sealed record SoroArticle(
    string Id,
    string Title,
    string Slug,
    string Excerpt,
    string? ImageUrl,
    DateTimeOffset Published);

/// <summary>
/// Reads the public Soro embed script. Article bodies are not in that script;
/// they are loaded separately and are never rewritten here.
/// </summary>
public static class SoroBlogParser
{
    public const string Marker = "var SORO_ARTICLES = ";

    public const string FirstPageMarker = "SORO_FIRST_PAGE";

    /// <summary>
    /// Understands both Soro embed formats:
    ///   old: var SORO_ARTICLES = [ {...}, ... ]
    ///   new (Dec 2026): var SORO_FIRST_PAGE = {"page":1,"totalPages":1,"articles":[ {...}, ... ]}
    /// Tolerant of var/let/const and extra whitespace. Returns an empty list when
    /// nothing usable is found, so callers can fall back to a cached list.
    /// </summary>
    public static IReadOnlyList<SoroArticle> Parse(string? script)
    {
        if (string.IsNullOrEmpty(script))
            return Array.Empty<SoroArticle>();

        // 1) Old format: array right after the marker.
        foreach (Match m in OldMarkerRegex.Matches(script))
        {
            var json = ReadJsonArray(script, m.Index + m.Length);
            var list = ParseArrayJson(json);
            if (list.Count > 0)
                return list;
        }

        // 2) New format: object with an "articles" array.
        foreach (Match m in FirstPageRegex.Matches(script))
        {
            var obj = ReadJsonObject(script, m.Index + m.Length);
            if (obj == null)
                continue;
            try
            {
                using var doc = JsonDocument.Parse(obj);
                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("articles", out var arts)
                    && arts.ValueKind == JsonValueKind.Array)
                {
                    var list = ReadArticles(arts);
                    if (list.Count > 0)
                        return list;
                }
            }
            catch (JsonException)
            {
            }
        }

        return Array.Empty<SoroArticle>();
    }

    private static readonly Regex OldMarkerRegex = new(
        @"(?:var|let|const)?\s*SORO_ARTICLES\s*=\s*(?=\[)",
        RegexOptions.Compiled);

    private static readonly Regex FirstPageRegex = new(
        @"(?:var|let|const)?\s*" + FirstPageMarker + @"\s*=\s*(?=\{)",
        RegexOptions.Compiled);

    private static IReadOnlyList<SoroArticle> ParseArrayJson(string? json)
    {
        if (json == null)
            return Array.Empty<SoroArticle>();

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return Array.Empty<SoroArticle>();
            return ReadArticles(doc.RootElement);
        }
        catch (JsonException)
        {
            return Array.Empty<SoroArticle>();
        }
    }

    private static List<SoroArticle> ReadArticles(JsonElement array)
    {
        var list = new List<SoroArticle>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                continue;

            var title = Text(item, "title");
            var slug = BlogUrls.Slugify(Text(item, "slug"));
            var id = Text(item, "id");
            if (title.Length == 0 || slug.Length == 0 || id.Length == 0)
                continue;
            if (!seen.Add(slug))
                continue;

            DateTimeOffset published = DateTimeOffset.UnixEpoch;
            var iso = Text(item, "isoDate");
            if (DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
                published = parsed;

            list.Add(new SoroArticle(
                id,
                title,
                slug,
                Text(item, "excerpt"),
                BlogHtml.SafeImage(Text(item, "image")),
                published));
        }

        return list;
    }

    private static string Text(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
            return "";
        return (value.GetString() ?? "").Trim();
    }

    internal static string? ReadJsonArray(string script, int start)
    {
        while (start < script.Length && char.IsWhiteSpace(script[start]))
            start++;
        if (start >= script.Length || script[start] != '[')
            return null;

        var depth = 0;
        var inString = false;
        var escaped = false;
        for (var i = start; i < script.Length; i++)
        {
            var c = script[i];
            if (inString)
            {
                if (escaped)
                    escaped = false;
                else if (c == '\\')
                    escaped = true;
                else if (c == '"')
                    inString = false;
                continue;
            }

            if (c == '"')
                inString = true;
            else if (c == '[')
                depth++;
            else if (c == ']')
            {
                depth--;
                if (depth == 0)
                    return script.Substring(start, i - start + 1);
            }
        }

        return null;
    }

    /// <summary>Reads a balanced {...} JSON object starting at or after <paramref name="start"/>.</summary>
    internal static string? ReadJsonObject(string script, int start)
    {
        while (start < script.Length && char.IsWhiteSpace(script[start]))
            start++;
        if (start >= script.Length || script[start] != '{')
            return null;

        var depth = 0;
        var inString = false;
        var escaped = false;
        for (var i = start; i < script.Length; i++)
        {
            var c = script[i];
            if (inString)
            {
                if (escaped)
                    escaped = false;
                else if (c == '\\')
                    escaped = true;
                else if (c == '"')
                    inString = false;
                continue;
            }

            if (c == '"')
                inString = true;
            else if (c == '{')
                depth++;
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                    return script.Substring(start, i - start + 1);
            }
        }

        return null;
    }
}
