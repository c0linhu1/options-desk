using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class TradeByIdTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private decimal Mid(string symbol)
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(symbol).Mid;
    }

    [Fact]
    public async Task BookingPointsAtTheStoredTrade()
    {
        var client = await _factory.TradingClientAsync();
        var call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
        var mid = Mid(call);

        var booked = await client.BookAsync(call, "Buy", 10, mid);
        Assert.Equal(HttpStatusCode.Created, booked.StatusCode);
        var id = (await booked.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("tradeId").GetInt32();
        Assert.Equal($"/api/trades/{id}", booked.Headers.Location?.AbsolutePath);

        var trade = await client.GetFromJsonAsync<JsonElement>(booked.Headers.Location);
        Assert.Equal(id, trade.GetProperty("id").GetInt32());
        Assert.Equal(call, trade.GetProperty("symbol").GetString());
        Assert.Equal("AAPL", trade.GetProperty("underlying").GetString());
        Assert.Equal("Buy", trade.GetProperty("side").GetString());
        Assert.Equal((10, 100), (trade.GetProperty("quantity").GetInt32(), trade.GetProperty("multiplier").GetInt32()));
        Assert.Equal(mid, trade.GetProperty("price").GetDecimal());
        Assert.Equal(10 * mid * 100, trade.GetProperty("notional").GetDecimal());
        Assert.Equal(("trader1", "ACCT1"), (trade.GetProperty("trader").GetString(), trade.GetProperty("account").GetString()));
        Assert.Equal(("2026-10-14", "2026-10-15"), (trade.GetProperty("tradeDate").GetString(), trade.GetProperty("settleDate").GetString()));
    }

    [Fact]
    public async Task StockNotionalHasNoMultiplier()
    {
        _factory.AddTrades(("KO", Side.Sell, 250, 70.00m));
        var trade = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/trades/1");
        Assert.Equal(("KO", "Sell", 1), (trade.GetProperty("symbol").GetString(), trade.GetProperty("side").GetString(),
            trade.GetProperty("multiplier").GetInt32()));
        Assert.Equal(17_500m, trade.GetProperty("notional").GetDecimal());
    }

    [Fact]
    public async Task ReadingNeedsNoAntiforgeryToken()
    {
        _factory.AddTrades(("KO", Side.Buy, 1, 70.00m));
        var response = await _factory.CreateClient().GetAsync("/api/trades/1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnknownIdIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/api/trades/42");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task BookingStillRequiresTheToken()
    {
        var response = await _factory.CreateClient().BookAsync("AAPL", "Buy", 100, 228.50m);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
