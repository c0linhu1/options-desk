using System.Net;
using System.Text.RegularExpressions;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class BlotterTotalsTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static Trade Trade(string symbol, Side side, int quantity, decimal price, int multiplier = 1) => new()
    {
        Symbol = symbol,
        Underlying = symbol.Split(" ")[0],
        Side = side,
        Quantity = quantity,
        Price = price,
        Multiplier = multiplier,
        Trader = "trader1",
        Account = "ACCT1",
    };

    [Fact]
    public void SumsAndAveragesEachSide()
    {
        var totals = BlotterTotals.Of([
            Trade("AAPL", Side.Buy, 100, 228.50m),
            Trade("AAPL  261016C00230000", Side.Buy, 10, 4.00m, 100),
            Trade("KO", Side.Sell, 200, 69.80m),
        ])!;
        Assert.Equal(3, totals.Count);
        Assert.Equal((26_850m, 13_425m), (totals.Bought, totals.AverageBuy));
        Assert.Equal((13_960m, 13_960m), (totals.Sold, totals.AverageSell));
    }

    [Fact]
    public void EmptyBlotterHasNoTotals() => Assert.Null(BlotterTotals.Of([]));

    [Fact]
    public async Task TradesPageShowsTheTotals()
    {
        var client = await _factory.TradingClientAsync();
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Buy", 100, 228.50m)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("KO", "Sell", 200, 69.80m)).StatusCode);

        var html = await client.GetStringAsync("/Trades");
        var block = Regex.Replace(Regex.Match(html, "<dl[^>]*id=\"blotter-totals\">(.*?)</dl>", RegexOptions.Singleline)
            .Groups[1].Value, @"\s+", " ");
        Assert.Contains("<dt class=\"col-sm-2\">Trades</dt> <dd class=\"col-sm-10\">2</dd>", block);
        Assert.Contains("$22,850 &middot; average $22,850", block);
        Assert.Contains("$13,960 &middot; average $13,960", block);
    }

    [Fact]
    public async Task EmptyBlotterShowsNoTotals()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Trades");
        Assert.DoesNotContain("blotter-totals", html);
    }
}
