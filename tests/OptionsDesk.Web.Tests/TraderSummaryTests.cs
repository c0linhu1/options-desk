using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class TraderSummaryTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static Trade Stock(string trader, string symbol, Side side, int quantity, decimal price) => new()
    {
        Symbol = symbol,
        Underlying = symbol,
        Side = side,
        Quantity = quantity,
        Price = price,
        Multiplier = 1,
        Trader = trader,
        Account = "ACCT1",
        TradeDate = DeskFactory.AsOf,
        SettleDate = MarketCalendar.SettlementDate(DeskFactory.AsOf),
    };

    private static readonly Trade[] Book =
    [
        Stock("trader1", "AAPL", Side.Buy, 100, 220m),
        Stock("trader1", "AAPL", Side.Sell, 50, 230m),
        Stock("trader2", "KO", Side.Sell, 100, 70m),
    ];

    [Fact]
    public void ReplaysEachTradersOwnPositions()
    {
        var marks = new Dictionary<string, decimal> { ["AAPL"] = 228.50m, ["KO"] = 69.80m };
        var rows = TraderSummary.Of(Book, s => marks[s]);
        Assert.Equal(
        [
            new TraderRow("trader1", 2, 500m, 425m), // 50 sold $10 over cost; 50 left, $8.50 up
            new TraderRow("trader2", 1, 0m, 20m), // short 100 KO at 70, marked at 69.80
        ], rows);
    }

    [Fact]
    public void TradersOnTheSameSymbolKeepSeparateAverageCosts()
    {
        var rows = TraderSummary.Of(
        [
            Stock("trader1", "AAPL", Side.Buy, 100, 220m),
            Stock("trader2", "AAPL", Side.Buy, 100, 230m),
            Stock("trader1", "AAPL", Side.Sell, 100, 225m),
        ], _ => 228.50m);
        Assert.Equal((500m, 0m), (rows[0].RealizedPnl, rows[0].UnrealizedPnl));
        Assert.Equal((0m, -150m), (rows[1].RealizedPnl, rows[1].UnrealizedPnl));
    }

    [Fact]
    public async Task TradersPageListsEachTraderWithTotals()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
            db.Database.EnsureCreated();
            db.Trades.AddRange(Book.Select(t => Stock(t.Trader, t.Symbol, t.Side, t.Quantity, t.Price)));
            db.SaveChanges();
        }

        var html = await _factory.CreateClient().GetStringAsync("/Traders");
        var rows = Regex.Matches(html, "<tr>(.*?)</tr>", RegexOptions.Singleline)
            .Select(m => Regex.Replace(Regex.Replace(m.Groups[1].Value, "<[^>]+>", " "), @"\s+", " ").Trim())
            .ToList();
        Assert.Contains("trader1 2 $500 $425 Trades", rows);
        Assert.Contains("trader2 1 $0 $20 Trades", rows);
        Assert.Contains("<td class=\"num pos\">$500</td>", html[html.IndexOf("<tfoot>")..]);
        Assert.Contains("<td class=\"num pos\">$445</td>", html[html.IndexOf("<tfoot>")..]);
    }

    [Fact]
    public async Task NoTradesSaysSo()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Traders");
        Assert.Contains("No trades yet.", html);
    }
}
