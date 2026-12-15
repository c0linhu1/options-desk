using System.Text.RegularExpressions;

namespace OptionsDesk.Web.Tests;

public class NavTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("/", "Underlyings")]
    [InlineData("/Chain/MSFT", "Chain")]
    [InlineData("/Positions", "Positions")]
    [InlineData("/Trades?underlying=AAPL", "Trades")]
    [InlineData("/Risk", "Risk")]
    public async Task MarksTheCurrentPageOnly(string url, string label)
    {
        var navbar = Navbar(await _factory.CreateClient().GetStringAsync(url));
        var current = Regex.Matches(navbar, "<a ([^>]*)>([^<]*)</a>")
            .Where(m => m.Groups[1].Value.Contains("aria-current=\"page\""))
            .ToList();
        var link = Assert.Single(current);
        Assert.Equal(label, link.Groups[2].Value);
        Assert.Contains("class=\"nav-link active\"", link.Groups[1].Value);
        Assert.Single(Regex.Matches(navbar, "nav-link active"));
    }

    [Fact]
    public async Task ErrorPageMarksNoPage()
    {
        var navbar = Navbar(await _factory.CreateClient().GetStringAsync("/Home/Error"));
        Assert.Contains("Underlyings", navbar);
        Assert.DoesNotContain("aria-current", navbar);
        Assert.DoesNotContain("active", navbar);
    }

    // The chain page's expiry tabs are nav-links too, so look only at the site navbar.
    private static string Navbar(string html) =>
        Regex.Match(html, "<nav class=\"navbar.*?</nav>", RegexOptions.Singleline).Value;
}
