using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class ChainLinkTests : IDisposable
{
    private static readonly IReadOnlyList<DateOnly> Listed = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 4);
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("AAPL", "/Chain/AAPL")]
    [InlineData(" ko ", "/Chain/KO")]
    [InlineData("BRK.B", "/Chain/BRK.B")]
    public void StockLinksToItsChain(string symbol, string expected) => Assert.Equal(expected, ChainLink.For(symbol, Listed));

    [Fact]
    public void OptionLinksToItsExpiry()
    {
        var put = new OptionContract("SPY", Listed[2], 560, OptionRight.Put);
        Assert.Equal($"/Chain/SPY?expiry={Listed[2]:yyyy-MM-dd}", ChainLink.For(put.Symbol, Listed));
    }

    [Fact]
    public void OptionOnAnExpiryNoLongerListedHasNoLink()
    {
        var expired = new OptionContract("AAPL", new DateOnly(2026, 9, 18), 230, OptionRight.Call);
        Assert.Null(ChainLink.For(expired.Symbol, Listed));
    }

    [Fact]
    public async Task PositionsPageLinksEachSymbol()
    {
        var call = new OptionContract("AAPL", Listed[1], 230, OptionRight.Call).Symbol;
        _factory.AddTrades(("KO", Side.Buy, 100, 69.80m), (call, Side.Buy, 5, 9.00m));

        var html = await _factory.CreateClient().GetStringAsync("/Positions");
        Assert.Contains("<a href=\"/Chain/KO\">KO</a>", html);
        Assert.Contains($"<a href=\"/Chain/AAPL?expiry={Listed[1]:yyyy-MM-dd}\">{call}</a>", html);
    }

    [Fact]
    public async Task EveryLinkOnThePageOpensTheChain()
    {
        var put = new OptionContract("MSFT", Listed[3], 420, OptionRight.Put).Symbol;
        _factory.AddTrades(("NVDA", Side.Sell, 50, 138.40m), (put, Side.Sell, 2, 12.00m));

        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/Positions");
        var links = System.Text.RegularExpressions.Regex.Matches(html, "<a href=\"(/Chain/[^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(2, links.Count);
        foreach (var link in links)
            (await client.GetAsync(System.Net.WebUtility.HtmlDecode(link))).EnsureSuccessStatusCode();
    }
}
