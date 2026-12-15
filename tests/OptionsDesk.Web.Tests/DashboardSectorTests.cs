using System.Text.RegularExpressions;

namespace OptionsDesk.Web.Tests;

public class DashboardSectorTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<List<string>> Symbols(string url)
    {
        var html = await _factory.CreateClient().GetStringAsync(url);
        return Regex.Matches(html, "<td><strong>([A-Z]+)</strong></td>").Select(m => m.Groups[1].Value).ToList();
    }

    [Fact]
    public async Task AllSectorsByDefault()
    {
        Assert.Equal(["AAPL", "JPM", "KO", "MSFT", "NVDA", "SPY", "TSLA", "XOM"], await Symbols("/"));
        Assert.Equal(await Symbols("/"), await Symbols("/?sector="));
    }

    [Theory]
    [InlineData("Technology", new[] { "AAPL", "MSFT", "NVDA" })]
    [InlineData("technology", new[] { "AAPL", "MSFT", "NVDA" })]
    [InlineData("Energy", new[] { "XOM" })]
    [InlineData("Utilities", new string[0])]
    public async Task FiltersBySector(string sector, string[] expected)
    {
        Assert.Equal(expected, await Symbols($"/?sector={sector}"));
    }

    [Fact]
    public async Task DropdownListsEachSectorOnceAndKeepsTheChoice()
    {
        var html = await _factory.CreateClient().GetStringAsync("/?sector=Financials");
        var options = Regex.Matches(html, "<option value=\"([^\"]*)\"( selected=\"selected\")?>").ToList();
        Assert.Equal(["", "Consumer", "Energy", "Financials", "Index", "Staples", "Technology"],
            options.Select(o => o.Groups[1].Value));
        Assert.Equal("Financials", Assert.Single(options, o => o.Groups[2].Success).Groups[1].Value);
    }

    [Fact]
    public async Task EmptySectorSaysSo()
    {
        var html = await _factory.CreateClient().GetStringAsync("/?sector=Utilities");
        Assert.Contains("No underlyings in that sector.", html);
    }
}
