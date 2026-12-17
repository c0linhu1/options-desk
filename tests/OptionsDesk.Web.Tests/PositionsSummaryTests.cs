using System.Net;
using System.Text.RegularExpressions;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class PositionsSummaryTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static PositionRow Row(string symbol, int quantity, decimal marketValue) =>
        new(symbol, symbol, quantity, 1, 0, 0, marketValue, 0, 0);

    private async Task<string> SummaryAsync()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Positions");
        var p = Regex.Match(html, "<p[^>]*id=\"positions-summary\">(.*?)</p>", RegexOptions.Singleline);
        return WebUtility.HtmlDecode(Regex.Replace(p.Groups[1].Value, @"\s+", " ").Trim());
    }

    [Fact]
    public void GrossCountsEveryPositionsValue()
    {
        var m = new PositionsViewModel([Row("AAPL", 100, 22_850m), Row("KO", 300, 20_940m), Row("MSFT", 0, 0m)]);
        Assert.Equal(2, m.OpenCount);
        Assert.Equal(43_790m, m.GrossMarketValue);
    }

    [Fact]
    public async Task PageSummarisesTheOpenBook()
    {
        _factory.AddTrades(("AAPL", Side.Buy, 100, 228.50m), ("KO", Side.Buy, 300, 69.80m));
        Assert.Equal("2 open positions \u00b7 gross market value $43,790", await SummaryAsync());
    }

    [Fact]
    public async Task ClosedPositionsAreNotCounted()
    {
        _factory.AddTrades(("AAPL", Side.Buy, 100, 228.50m), ("AAPL", Side.Sell, 100, 229.00m), ("XOM", Side.Buy, 10, 118.30m));
        Assert.Equal("1 open position \u00b7 gross market value $1,183", await SummaryAsync());
    }

    [Fact]
    public async Task NoSummaryWithoutPositions()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Positions");
        Assert.DoesNotContain("positions-summary", html);
    }
}
