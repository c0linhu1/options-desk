using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class PreTradeCheckApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string Call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static Task<HttpResponseMessage> CheckAsync(HttpClient client, string symbol, string side, int quantity,
        decimal price) =>
        client.PostAsJsonAsync("/api/trades/check", new { symbol, side, quantity, price, account = "ACCT1" });

    private decimal Mid(string symbol)
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(symbol).Mid;
    }

    private int TradeCount()
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<DeskDbContext>().Trades.Count();
    }

    [Fact]
    public async Task CleanStockTicketPassesWithItsNotional()
    {
        var client = await _factory.TradingClientAsync();
        var result = await (await CheckAsync(client, "aapl", "Buy", 100, 228.50m)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(result.GetProperty("passes").GetBoolean());
        Assert.Equal("AAPL", result.GetProperty("symbol").GetString());
        Assert.Equal(22_850m, result.GetProperty("notional").GetDecimal());
        Assert.Empty(result.GetProperty("problems").EnumerateArray());
    }

    [Fact]
    public async Task CleanOptionTicketPasses()
    {
        var client = await _factory.TradingClientAsync();
        var response = await CheckAsync(client, Call, "Buy", 10, Mid(Call));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(result.GetProperty("passes").GetBoolean());
        Assert.Equal(Call, result.GetProperty("symbol").GetString());
    }

    [Fact]
    public async Task ReportsTheProblemsBookingWouldReject()
    {
        var client = await _factory.TradingClientAsync();

        var big = await (await CheckAsync(client, "AAPL", "Buy", 60_000, 228.50m)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(big.GetProperty("passes").GetBoolean());
        Assert.Contains(big.GetProperty("problems").EnumerateArray(), p => p.GetString()!.Contains("exceeds the 50,000 limit"));

        var fat = await (await CheckAsync(client, Call, "Buy", 10, Mid(Call) * 2)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(fat.GetProperty("passes").GetBoolean());
        Assert.Contains("from the mid", fat.GetProperty("problems")[0].GetString());
    }

    [Fact]
    public async Task NothingIsBooked()
    {
        var client = await _factory.TradingClientAsync();
        await CheckAsync(client, "AAPL", "Buy", 100, 228.50m);
        await CheckAsync(client, Call, "Sell", 5, Mid(Call));
        Assert.Equal(0, TradeCount());
    }

    [Fact]
    public async Task BadQuantityIsAProblemNotAnError()
    {
        var client = await _factory.TradingClientAsync();
        var result = await (await CheckAsync(client, "AAPL", "Buy", 0, 228.50m)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(result.GetProperty("passes").GetBoolean());
        Assert.Contains("quantity must be positive", result.GetProperty("problems")[0].GetString());
    }

    [Fact]
    public async Task UnknownSymbolIs404()
    {
        var client = await _factory.TradingClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await CheckAsync(client, "NOPE", "Buy", 1, 1m)).StatusCode);
    }

    [Fact]
    public async Task RequiresTheAntiforgeryToken()
    {
        var response = await CheckAsync(_factory.CreateClient(), "AAPL", "Buy", 100, 228.50m);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
