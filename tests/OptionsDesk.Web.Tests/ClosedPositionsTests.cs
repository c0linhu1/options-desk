using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class ClosedPositionsTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public ClosedPositionsTests()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        db.Database.EnsureCreated();
        db.Trades.AddRange(
            Stock("AAPL", Side.Buy, 100, 220m),
            Stock("AAPL", Side.Sell, 100, 230m), // closed out at a $1,000 profit
            Stock("MSFT", Side.Buy, 10, 430m));
        db.SaveChanges();
    }

    public void Dispose() => _factory.Dispose();

    private static Trade Stock(string symbol, Side side, int quantity, decimal price) => new()
    {
        Symbol = symbol,
        Underlying = symbol,
        Side = side,
        Quantity = quantity,
        Price = price,
        Multiplier = 1,
        Trader = "trader1",
        Account = "ACCT1",
        TradeDate = DeskFactory.AsOf,
        SettleDate = MarketCalendar.SettlementDate(DeskFactory.AsOf),
    };

    private static List<string> Symbols(string html) =>
        Regex.Matches(Regex.Match(html, "<tbody>(.*?)</tbody>", RegexOptions.Singleline).Groups[1].Value,
                @"<tr>\s*<td>[^<]*</td>\s*<td[^>]*>([^<]*)</td>")
            .Select(m => m.Groups[1].Value).ToList();

    [Fact]
    public async Task ClosedPositionsAreHiddenByDefault()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Positions");
        Assert.Equal(["MSFT"], Symbols(html));
        Assert.Contains("Show closed (1)</a>", html);
    }

    [Fact]
    public async Task ShowClosedListsEveryPosition()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Positions?closed=true");
        Assert.Equal(["AAPL", "MSFT"], Symbols(html));
        Assert.Contains("Hide closed</a>", html);
    }

    [Fact]
    public async Task TotalsStillIncludeClosedPositions()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Positions");
        var footer = Regex.Match(html, "<tfoot>(.*?)</tfoot>", RegexOptions.Singleline).Groups[1].Value;
        Assert.Contains("<td class=\"num pos\">$1,000</td>", footer);
    }
}
