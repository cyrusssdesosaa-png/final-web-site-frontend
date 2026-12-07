using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace WallyWombatsPublic_MVC.Models;

public sealed class SoroBlogClient
{
    public const string EmbedToken = "dfaf496a-5d9e-425c-a7ad-5daef7ed7a7a";

    private const string FreshKey = "soro-articles";
    private const string StaleKey = "soro-articles-stale";

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SoroBlogClient> _logger;
    private readonly string _diskCachePath;
    private readonly object _diskLock = new();

    public SoroBlogClient(HttpClient http, IMemoryCache cache, ILogger<SoroBlogClient> logger, IWebHostEnvironment env)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
        // Last-known-good article list. App_Data is not served by IIS and is kept
        // across uploads, so the blog survives Soro outages and format changes.
        _diskCachePath = Path.Combine(env.ContentRootPath, "App_Data", "soro-cache.json");
    }

    public async Task<IReadOnlyList<SoroArticle>> GetArticlesAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(FreshKey, out IReadOnlyList<SoroArticle>? fresh) && fresh != null)
            return fresh;

        IReadOnlyList<SoroArticle> articles = Array.Empty<SoroArticle>();
        try
        {
            var script = await _http.GetStringAsync("api/embed/" + EmbedToken, cancellationToken);
            articles = SoroBlogParser.Parse(script);
            if (articles.Count == 0)
                _logger.LogWarning("Soro embed script was fetched but no articles were parsed (format change?).");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Soro article list could not be refreshed.");
        }

        if (articles.Count > 0)
        {
            _cache.Set(FreshKey, articles, TimeSpan.FromMinutes(20));
            _cache.Set(StaleKey, articles, TimeSpan.FromHours(12));
            SaveDiskCache(articles);
            return articles;
        }

        // Empty or failed: use the in-memory stale copy, then the disk copy.
        if (_cache.TryGetValue(StaleKey, out IReadOnlyList<SoroArticle>? stale) && stale is { Count: > 0 })
            return stale;

        var disk = LoadDiskCache();
        if (disk.Count > 0)
        {
            _logger.LogWarning("Using last-known-good Soro article list from disk ({Count} articles).", disk.Count);
            // Short fresh window so we retry Soro soon instead of every request.
            _cache.Set(FreshKey, disk, TimeSpan.FromMinutes(5));
            _cache.Set(StaleKey, disk, TimeSpan.FromHours(12));
            return disk;
        }

        return Array.Empty<SoroArticle>();
    }

    private void SaveDiskCache(IReadOnlyList<SoroArticle> articles)
    {
        try
        {
            lock (_diskLock)
            {
                var dir = Path.GetDirectoryName(_diskCachePath)!;
                Directory.CreateDirectory(dir);
                var tmp = _diskCachePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(articles));
                File.Move(tmp, _diskCachePath, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not write Soro disk cache.");
        }
    }

    private IReadOnlyList<SoroArticle> LoadDiskCache()
    {
        try
        {
            lock (_diskLock)
            {
                if (!File.Exists(_diskCachePath))
                    return Array.Empty<SoroArticle>();
                var list = JsonSerializer.Deserialize<List<SoroArticle>>(File.ReadAllText(_diskCachePath));
                return list ?? new List<SoroArticle>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read Soro disk cache.");
            return Array.Empty<SoroArticle>();
        }
    }

    public async Task<string?> GetArticleHtmlAsync(string? articleId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(articleId))
            return null;

        var key = "soro-body:" + articleId;
        if (_cache.TryGetValue(key, out string? html))
            return html;

        var miss = "soro-body-miss:" + articleId;
        if (_cache.TryGetValue(miss, out _))
            return null;

        try
        {
            var json = await _http.GetStringAsync("api/embed/" + EmbedToken + "/article/" + Uri.EscapeDataString(articleId), cancellationToken);
            using var doc = JsonDocument.Parse(json);
            html = doc.RootElement.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String
                ? content.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(html))
            {
                _cache.Set(miss, true, TimeSpan.FromMinutes(2));
                return null;
            }

            _cache.Set(key, html, TimeSpan.FromHours(6));
            return html;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Soro article {ArticleId} could not be loaded.", articleId);
            _cache.Set(miss, true, TimeSpan.FromMinutes(2));
            return null;
        }
    }
}
