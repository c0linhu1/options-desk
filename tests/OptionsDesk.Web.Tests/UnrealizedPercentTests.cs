using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class UnrealizedPercentTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static PositionRow Row(int quantity, decimal average, decimal mark, int multiplier = 1) =>
        new("X", "X", quantity, multiplier, average, mark, quantity * mark * multiplier, 0,
            quantity * (mark - average) * multiplier);

    [Fact]
    public void LongGainsWhenThePriceRises()
    {
        Assert.Equal(0.10, PositionReturn.UnrealizedOfCost(Row(100, 50m, 55m))!.Value, 12);
        Assert.Equal(-0.10, PositionReturn.UnrealizedOfCost(Row(100, 50m, 45m))!.Value, 12);
    }

    [Fact]
    public void ShortGainsWhenThePriceFalls()
    {
        Assert.Equal(0.10, PositionReturn.UnrealizedOfCost(Row(-100, 50m, 45m))!.Value, 12);
        Assert.Equal(-0.10, PositionReturn.UnrealizedOfCost(Row(-100, 50m, 55m))!.Value, 12);
    }

    [Fact]
    public void MultiplierCancelsOut()
    {
        // 10 contracts bought at 4.00, marked at 5.00: $1,000 on $4,000 of premium.
        Assert.Equal(0.25, PositionReturn.UnrealizedOfCost(Row(10, 4.00m, 5.00m, 100))!.Value, 12);
    }

    [Fact]
    public void FlatPositionHasNoPercent()
    {
        Assert.Null(PositionReturn.UnrealizedOfCost(Row(0, 0m, 71m)));
    }

    [Fact]
    public async Task PositionsPageShowsThePercent()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
            foreach (var (symbol, side, quantity, price) in new[]
            {
                ("AAPL", Side.Buy, 100, 220m), ("MSFT", Side.Sell, 100, 440m), ("KO", Side.Buy, 100, 70m),
                ("KO", Side.Sell, 100, 71m),
            })
            {
                db.Trades.Add(new Trade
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
                    BookedAt = DateTimeOffset.UnixEpoch,
                });
            }
            db.SaveChanges();
        }

        var html = await _factory.CreateClient().GetStringAsync("/Positions");
        Assert.Contains("Unrealized %", html);
        // AAPL bought at 220, marked at the seeded spot 228.50; MSFT sold short at 440, marked at 432.10.
        Assert.Equal("3.9%", Percent(html, "AAPL"));
        Assert.Equal("1.8%", Percent(html, "MSFT"));
        Assert.Equal("", Percent(html, "KO"));
        Assert.Contains("class=\"num pos\" data-value=\"0.0179", html);
    }

    private static string Percent(string html, string symbol)
    {
        var row = Regex.Match(html, $"<td class=\"font-monospace\">{symbol}</td>(.*?)</tr>", RegexOptions.Singleline);
        Assert.True(row.Success, $"no row for {symbol}");
        var cells = Regex.Matches(row.Groups[1].Value, "<td[^>]*>(.*?)</td>", RegexOptions.Singleline);
        return cells[5].Groups[1].Value.Trim();
    }
}
