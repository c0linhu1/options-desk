using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class PositionSubtotalTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string AaplCall = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private void Seed(
        params (string Symbol, string Underlying, Side Side, int Quantity, decimal Price, int Multiplier)[] trades)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        foreach (var t in trades)
        {
            db.Trades.Add(new Trade
            {
                Symbol = t.Symbol,
                Underlying = t.Underlying,
                Side = t.Side,
                Quantity = t.Quantity,
                Price = t.Price,
                Multiplier = t.Multiplier,
                Trader = "trader1",
                Account = "ACCT1",
                TradeDate = DeskFactory.AsOf,
                SettleDate = MarketCalendar.SettlementDate(DeskFactory.AsOf),
                BookedAt = DateTimeOffset.UnixEpoch,
            });
        }
        db.SaveChanges();
    }

    [Fact]
    public void GroupsKeepTheirOrderAndSumTheirRows()
    {
        PositionRow Row(string symbol, string underlying, decimal mv, decimal unrealized, decimal realized) =>
            new(symbol, underlying, 1, 1, 0, 0, mv, realized, unrealized);
        var groups = PositionGroup.Of(
        [
            Row("AAPL", "AAPL", 100, 10, 1), Row(AaplCall, "AAPL", -40, -5, 2), Row("MSFT", "MSFT", 300, -7, 0),
        ]);

        Assert.Equal(["AAPL", "MSFT"], groups.Select(g => g.Underlying));
        Assert.Equal((60m, 5m, 3m), (groups[0].MarketValue, groups[0].UnrealizedPnl, groups[0].RealizedPnl));
        Assert.Equal((300m, -7m, 0m), (groups[1].MarketValue, groups[1].UnrealizedPnl, groups[1].RealizedPnl));
    }

    [Fact]
    public async Task EachUnderlyingGetsASubtotalAfterItsPositions()
    {
        Seed(("AAPL", "AAPL", Side.Buy, 200, 225m, 1), (AaplCall, "AAPL", Side.Sell, 5, 4.10m, 100),
            ("MSFT", "MSFT", Side.Buy, 100, 430m, 1), ("MSFT", "MSFT", Side.Sell, 40, 433m, 1));
        IReadOnlyList<PositionRow> positions;
        using (var scope = _factory.Services.CreateScope())
            positions = scope.ServiceProvider.GetRequiredService<PortfolioService>().Positions();

        var html = await _factory.CreateClient().GetStringAsync("/Positions");
        var bodies = Regex.Matches(html, "<tbody>(.*?)</tbody>", RegexOptions.Singleline).Select(m => m.Groups[1].Value)
            .ToList();
        Assert.Equal(2, bodies.Count);
        foreach (var (body, underlying) in bodies.Zip(["AAPL", "MSFT"]))
        {
            var rows = positions.Where(p => p.Underlying == underlying).ToList();
            var cells = Regex.Matches(body, "<tr( class=\"subtotal\")?>(.*?)</tr>", RegexOptions.Singleline).ToList();
            Assert.Equal(rows.Count + 1, cells.Count);
            Assert.All(cells.SkipLast(1), c => Assert.Contains($"<td>{underlying}</td>", c.Value));

            var subtotal = cells[^1];
            Assert.True(subtotal.Groups[1].Success, "the last row is the subtotal");
            Assert.Contains($"{underlying} subtotal", subtotal.Value);
            Assert.Equal(
                [Fmt.Money(rows.Sum(r => r.MarketValue)), Fmt.Money(rows.Sum(r => r.UnrealizedPnl)),
                    Fmt.Money(rows.Sum(r => r.RealizedPnl))],
                Regex.Matches(subtotal.Value, "<td class=\"num[^\"]*\">([^<]*)</td>").Select(m => m.Groups[1].Value));
        }

        // MSFT's realized P&L is the 40 shares sold $3 above cost.
        Assert.Equal(120m, positions.Single(p => p.Symbol == "MSFT").RealizedPnl);
        var footer = Regex.Match(html, "<tfoot>(.*?)</tfoot>", RegexOptions.Singleline).Value;
        Assert.Contains(Fmt.Money(positions.Sum(p => p.MarketValue)), footer);
    }
}
