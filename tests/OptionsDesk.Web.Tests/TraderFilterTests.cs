using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class TraderFilterTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public TraderFilterTests()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        foreach (var (trader, symbol) in new[] { ("trader1", "AAPL"), ("Alice", "KO"), ("alice", "MSFT"), ("bob", "XOM") })
        {
            db.Trades.Add(new Trade
            {
                Symbol = symbol,
                Underlying = symbol,
                Side = Side.Buy,
                Quantity = 10,
                Price = 100m,
                Multiplier = 1,
                Trader = trader,
                Account = "ACCT1",
                TradeDate = DeskFactory.AsOf,
                SettleDate = MarketCalendar.SettlementDate(DeskFactory.AsOf),
                BookedAt = DateTimeOffset.UnixEpoch,
            });
        }
        db.SaveChanges();
    }

    public void Dispose() => _factory.Dispose();

    private async Task<List<string>> SymbolsAsync(string query)
    {
        var html = await _factory.CreateClient().GetStringAsync($"/Trades{query}");
        return Regex.Matches(html, "<td class=\"font-monospace\">([^<]+)</td>").Select(m => m.Groups[1].Value).Order().ToList();
    }

    [Theory]
    [InlineData("trader1")]
    [InlineData("TRADER1")]
    [InlineData("Trader1")]
    [InlineData("%20trader1%20")]
    public async Task MatchesTheTraderInAnyCase(string trader) =>
        Assert.Equal(["AAPL"], await SymbolsAsync($"?trader={trader}"));

    [Fact]
    public async Task NamesThatDifferOnlyByCaseAreTheSameTrader() =>
        Assert.Equal(["KO", "MSFT"], await SymbolsAsync("?trader=ALICE"));

    [Fact]
    public async Task CombinesWithTheUnderlyingFilter() =>
        Assert.Equal(["KO"], await SymbolsAsync("?underlying=ko&trader=alice"));

    [Theory]
    [InlineData("?trader=carol")]
    [InlineData("?trader=ali")] // whole names only
    public async Task UnknownTraderShowsNothing(string query) => Assert.Empty(await SymbolsAsync(query));

    [Fact]
    public async Task BlankTraderShowsEveryone() => Assert.Equal(4, (await SymbolsAsync("?trader=%20")).Count);
}
