using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class TradesQueryApiTests : IDisposable
{
    private readonly DeskFactory _factory = new();
    private readonly HttpClient _client;

    public TradesQueryApiTests()
    {
        _client = _factory.CreateClient(); // starts the app, which seeds the underlyings
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        db.Trades.AddRange(
            Trade("AAPL", "trader1", new DateOnly(2026, 10, 12)),
            Trade("MSFT", "trader1", new DateOnly(2026, 10, 13)),
            Trade("AAPL", "trader2", new DateOnly(2026, 10, 13)),
            Trade("AAPL", "trader1", new DateOnly(2026, 10, 14)));
        db.SaveChanges();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static Trade Trade(string symbol, string trader, DateOnly date) => new()
    {
        Symbol = symbol,
        Underlying = symbol,
        Side = Side.Buy,
        Quantity = 100,
        Price = 100m,
        Multiplier = 1,
        Trader = trader,
        Account = "ACCT1",
        TradeDate = date,
        SettleDate = MarketCalendar.SettlementDate(date),
        BookedAt = DateTimeOffset.UnixEpoch,
    };

    private async Task<List<int>> Ids(string query)
    {
        var trades = await _client.GetFromJsonAsync<JsonElement>("/api/trades" + query);
        return trades.EnumerateArray().Select(t => t.GetProperty("id").GetInt32()).ToList();
    }

    [Fact]
    public async Task ReturnsEveryTradeNewestFirst()
    {
        Assert.Equal([4, 3, 2, 1], await Ids(""));
    }

    [Fact]
    public async Task FiltersByUnderlyingAndTraderLikeTheTradesPage()
    {
        Assert.Equal([4, 3, 1], await Ids("?underlying=aapl"));
        Assert.Equal([4, 1], await Ids("?underlying=AAPL&trader=trader1"));
    }

    [Fact]
    public async Task DateFiltersIncludeBothEnds()
    {
        Assert.Equal([3, 2], await Ids("?from=2026-10-13&to=2026-10-13"));
        Assert.Equal([4, 3, 2], await Ids("?from=2026-10-13"));
        Assert.Equal([3, 2, 1], await Ids("?to=2026-10-13"));
    }

    [Fact]
    public async Task ReturnsTheTradesFields()
    {
        var trade = (await _client.GetFromJsonAsync<JsonElement>("/api/trades?to=2026-10-12"))[0];
        Assert.Equal("AAPL", trade.GetProperty("symbol").GetString());
        Assert.Equal("Buy", trade.GetProperty("side").GetString());
        Assert.Equal("2026-10-12", trade.GetProperty("tradeDate").GetString());
        Assert.Equal("2026-10-13", trade.GetProperty("settleDate").GetString());
    }

    [Fact]
    public async Task FromAfterToIs400()
    {
        var response = await _client.GetAsync("/api/trades?from=2026-10-14&to=2026-10-13");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
