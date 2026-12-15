using System.Text.RegularExpressions;

namespace OptionsDesk.Web.Tests;

public class ThemeTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("/")]
    [InlineData("/Chain/AAPL")]
    [InlineData("/Positions")]
    [InlineData("/Trades")]
    [InlineData("/Risk")]
    public async Task EveryPageSetsTheThemeBeforeItsStylesheets(string url)
    {
        var html = await _factory.CreateClient().GetStringAsync(url);
        var head = Regex.Match(html, "<head>(.*?)</head>", RegexOptions.Singleline).Groups[1].Value;
        Assert.Contains("<meta name=\"color-scheme\" content=\"light dark\" />", head);
        var script = head.IndexOf("prefers-color-scheme: dark", StringComparison.Ordinal);
        Assert.True(script >= 0, "no theme script");
        Assert.Contains("dataset.bsTheme", head);
        Assert.True(script < head.IndexOf("<link rel=\"stylesheet\"", StringComparison.Ordinal),
            "the theme is set before the stylesheets load");
    }

    [Fact]
    public async Task GainAndLossColoursHaveDarkVariants()
    {
        var css = await _factory.CreateClient().GetStringAsync("/css/site.css");
        var dark = Regex.Match(css, @"\[data-bs-theme=""dark""\] \{(.*?)\}", RegexOptions.Singleline).Groups[1].Value;
        Assert.Contains("--desk-pos:", dark);
        Assert.Contains("--desk-neg:", dark);
        foreach (var rule in new[] { ".pos", ".neg", ".side-Buy", ".side-Sell" })
            Assert.Matches(Regex.Escape(rule) + @" \{\s*color: var\(--desk-(pos|neg)\);", css);
    }
}
