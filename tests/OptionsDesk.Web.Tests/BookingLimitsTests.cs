using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

/// <summary>Booking through the API enforces the registered limits against the current book.</summary>
public class BookingLimitsTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string Call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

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

    private static async Task<string> SingleProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return Assert.Single(body.GetProperty("problems").EnumerateArray()).GetString()!;
    }

    [Fact]
    public async Task ContractLimit()
    {
        using var desk = _factory.WithLimits(new RiskLimits { MaxOrderContracts = 20 });
        var client = await DeskFactory.TradingClientAsync(desk);
        Assert.Contains("order of 25 contracts exceeds the 20 limit", await SingleProblemAsync(await client.BookAsync(Call, "Buy", 25, Mid(Call))));
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(Call, "Buy", 20, Mid(Call))).StatusCode);
    }

    [Fact]
    public async Task NotionalLimitCountsTheMultiplier()
    {
        // 10 contracts at the mid are 10 x price x 100 of notional; the limit sits a dollar below that.
        var mid = Mid(Call);
        using var desk = _factory.WithLimits(new RiskLimits { MaxOrderNotional = 10 * mid * 100 - 1 });
        var client = await DeskFactory.TradingClientAsync(desk);
        Assert.Contains("order notional", await SingleProblemAsync(await client.BookAsync(Call, "Buy", 10, mid)));
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(Call, "Buy", 9, mid)).StatusCode);
    }

    [Fact]
    public async Task DeltaLimitUsesTheBookSoFar()
    {
        using var desk = _factory.WithLimits(new RiskLimits { MaxUnderlyingDelta = 1_000 });
        var client = await DeskFactory.TradingClientAsync(desk);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Buy", 900, 228.50m)).StatusCode);
        Assert.Contains("delta would be 1,100 shares", await SingleProblemAsync(await client.BookAsync("AAPL", "Buy", 200, 228.50m)));
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Sell", 200, 228.50m)).StatusCode);
        // Another underlying has its own delta.
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("KO", "Buy", 900, 69.80m)).StatusCode);
    }

    [Fact]
    public async Task VegaLimitIsOnTheWholeBook()
    {
        double vegaOfTen;
        using (var scope = _factory.Services.CreateScope())
            vegaOfTen = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(Call).Vega * 10 * 100;
        using var desk = _factory.WithLimits(new RiskLimits { MaxPortfolioVega = vegaOfTen * 1.5 });
        var client = await DeskFactory.TradingClientAsync(desk);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(Call, "Buy", 10, Mid(Call))).StatusCode);
        Assert.Contains("portfolio vega", await SingleProblemAsync(await client.BookAsync(Call, "Buy", 10, Mid(Call))));
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(Call, "Sell", 10, Mid(Call))).StatusCode);
    }

    [Fact]
    public async Task RejectedOrdersAreNotBooked()
    {
        using var desk = _factory.WithLimits(new RiskLimits { MaxOrderShares = 10 });
        var client = await DeskFactory.TradingClientAsync(desk);
        await client.BookAsync("AAPL", "Buy", 11, 228.50m);
        Assert.Equal(0, TradeCount());
    }
}
