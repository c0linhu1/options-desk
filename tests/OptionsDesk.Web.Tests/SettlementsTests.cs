using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class SettlementsTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static Trade Stock(string account, string symbol, Side side, int quantity, decimal price, DateOnly tradeDate) =>
        new()
        {
            Symbol = symbol,
            Underlying = symbol,
            Side = side,
            Quantity = quantity,
            Price = price,
            Multiplier = 1,
            Trader = "trader1",
            Account = account,
            TradeDate = tradeDate,
            SettleDate = MarketCalendar.SettlementDate(tradeDate),
        };

    private void Seed(params Trade[] trades)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        db.Database.EnsureCreated();
        db.Trades.AddRange(trades);
        db.SaveChanges();
    }

    private static List<string> CashRows(string html)
    {
        var table = Regex.Match(html, "<table[^>]*id=\"settlement-cash\">(.*?)</table>", RegexOptions.Singleline);
        return Regex.Matches(table.Groups[1].Value, "<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline)
            .Skip(1)
            .Select(r => Regex.Replace(Regex.Replace(r.Groups[1].Value, "<[^>]+>", " "), @"\s+", " ").Trim())
            .ToList();
    }

    [Fact]
    public void BuysPayAndSellsReceive()
    {
        var day = DeskFactory.AsOf;
        var model = SettlementsViewModel.For(day.AddDays(1),
        [
            Stock("ACCT1", "AAPL", Side.Buy, 100, 228.50m, day),
            Stock("ACCT1", "KO", Side.Sell, 100, 69.80m, day),
            Stock("ACCT2", "KO", Side.Sell, 200, 69.80m, day),
        ]);
        Assert.Equal([new AccountCash("ACCT1", 2, -15_870m), new AccountCash("ACCT2", 1, 13_960m)], model.Accounts);
        Assert.Equal(-1_910m, model.NetCash);
    }

    [Fact]
    public async Task DefaultsToTheNextSettlementDate()
    {
        Seed(
            Stock("ACCT1", "AAPL", Side.Buy, 100, 228.50m, DeskFactory.AsOf),
            Stock("ACCT2", "KO", Side.Sell, 200, 69.80m, DeskFactory.AsOf),
            Stock("ACCT1", "MSFT", Side.Buy, 10, 432.10m, DeskFactory.AsOf.AddDays(-1)));

        var html = await _factory.CreateClient().GetStringAsync("/Settlements");
        Assert.Contains("Settlements on Thu 2026-10-15", html);
        Assert.Equal(["ACCT1 1 -$22,850", "ACCT2 1 $13,960", "Net -$8,890"], CashRows(html));
    }

    [Fact]
    public async Task ADayWithNothingSettlingSaysSo()
    {
        Seed(Stock("ACCT1", "AAPL", Side.Buy, 100, 228.50m, DeskFactory.AsOf));
        var html = await _factory.CreateClient().GetStringAsync("/Settlements?date=2026-10-16");
        Assert.Contains("Nothing settles on this day.", html);
    }
}
