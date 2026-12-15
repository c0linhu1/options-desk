using System.Text.RegularExpressions;

namespace OptionsDesk.Web.Tests;

public class DashboardSearchTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task DashboardHasTheSearchBoxAndRowsCarryWhatItMatches()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        Assert.Contains("id=\"underlying-search\"", html);
        Assert.Contains("<tr data-symbol=\"AAPL\" data-name=\"Apple Inc.\">", html);
        Assert.Equal(8, Regex.Matches(html, "<tr data-symbol=").Count);
        Assert.Matches("src=\"/js/dashboard-search.js(\\?v=[^\"]+)?\"", html);
    }

    [Theory]
    [InlineData("/js/dashboard-search.js", "./search.js")]
    [InlineData("/js/search.js", "matchesQuery")]
    public async Task SearchScriptsAreServed(string url, string expected)
    {
        var response = await _factory.CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();
        Assert.Contains(expected, await response.Content.ReadAsStringAsync());
    }
}
