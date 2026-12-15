using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class TradesDateFilterTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public TradesDateFilterTests()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        foreach (var (underlying, day) in new[] { ("AAPL", 9), ("AAPL", 12), ("MSFT", 12), ("AAPL", 13), ("AAPL", 14) })
        {
            var date = new DateOnly(2026, 10, day);
            db.Trades.Add(new Trade
            {
                Symbol = underlying,
                Underlying = underlying,
                Side = Side.Buy,
                Quantity = 100,
                Price = 100m,
                Multiplier = 1,
                Trader = "trader1",
                Account = "ACCT1",
                TradeDate = date,
                SettleDate = MarketCalendar.SettlementDate(date),
                BookedAt = DateTimeOffset.UnixEpoch,
            });
        }
        db.SaveChanges();
    }

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("", "2026-10-09,2026-10-12,2026-10-12,2026-10-13,2026-10-14")]
    [InlineData("?from=2026-10-12&to=2026-10-13", "2026-10-12,2026-10-12,2026-10-13")] // both ends inclusive
    [InlineData("?from=2026-10-13", "2026-10-13,2026-10-14")]
    [InlineData("?to=2026-10-12", "2026-10-09,2026-10-12,2026-10-12")]
    [InlineData("?from=2026-10-12&to=2026-10-12&underlying=AAPL", "2026-10-12")]
    [InlineData("?from=2026-10-14&to=2026-10-12", "")]
    [InlineData("?from=&to=", "2026-10-09,2026-10-12,2026-10-12,2026-10-13,2026-10-14")]
    public async Task FiltersByTradeDate(string query, string expected)
    {
        var html = await _factory.CreateClient().GetStringAsync("/Trades" + query);
        var dates = Regex.Matches(html, @"<td>(\d{4}-\d{2}-\d{2})</td>\s*<td>\d{4}-\d{2}-\d{2}</td>")
            .Select(m => m.Groups[1].Value).Order();
        Assert.Equal(expected, string.Join(",", dates));
    }

    [Fact]
    public async Task FormKeepsTheDates()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Trades?from=2026-10-12&to=2026-10-13");
        Assert.Contains("name=\"from\" value=\"2026-10-12\"", html);
        Assert.Contains("name=\"to\" value=\"2026-10-13\"", html);
    }
}
