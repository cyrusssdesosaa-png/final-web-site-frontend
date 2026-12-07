using WallyWombatsPublic_MVC.Models;
using Xunit;

namespace WallyWombatsPublic.Tests;

public class SoroBlogParserTests
{
    [Fact]
    public void Parses_current_soro_first_page_format()
    {
        var script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "soro-embed-2026-12-08.js"));
        var articles = SoroBlogParser.Parse(script);
        Assert.Equal(29, articles.Count);
        Assert.Contains(articles, a => a.Slug == "indoor-playground-review-busy-families");
        Assert.Contains(articles, a => a.Slug == "things-to-do-with-toddlers-las-vegas");
    }

    [Fact]
    public void Parses_old_soro_articles_array_format()
    {
        var script = "var SORO_ARTICLES = [{\"id\":\"1\",\"slug\":\"old-post\",\"title\":\"Old post\",\"excerpt\":\"x\",\"isoDate\":\"2026-01-01T00:00:00Z\"}];";
        var articles = SoroBlogParser.Parse(script);
        Assert.Single(articles);
        Assert.Equal("old-post", articles[0].Slug);
    }

    [Theory]
    [InlineData("let   SORO_FIRST_PAGE={\"page\":1,\"articles\":[{\"id\":\"2\",\"slug\":\"spaced\",\"title\":\"Spaced\"}]}")]
    [InlineData("const SORO_FIRST_PAGE = {\"articles\":[{\"id\":\"3\",\"slug\":\"ordered\",\"title\":\"Ordered\"}],\"page\":1}")]
    public void Tolerates_whitespace_and_ordering(string script)
    {
        Assert.Single(SoroBlogParser.Parse(script));
    }

    [Fact]
    public void Returns_empty_for_unknown_format()
    {
        Assert.Empty(SoroBlogParser.Parse("var SOMETHING_ELSE = [];"));
        Assert.Empty(SoroBlogParser.Parse(null));
    }
}
