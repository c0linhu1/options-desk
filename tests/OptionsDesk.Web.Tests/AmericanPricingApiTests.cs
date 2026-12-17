using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class AmericanPricingApiTests : IDisposable
{
    private static readonly IReadOnlyList<DateOnly> Expiries = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 4);
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<JsonElement> PriceAsync(object body)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/pricing/american", body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task DeepInTheMoneyPutIsWorthMoreAmerican()
    {
        // KO 80 put, three months out, spot 69.80: exercising early to earn interest on the strike has value.
        var put = new OptionContract("KO", Expiries[3], 80, OptionRight.Put).Symbol;
        var r = await PriceAsync(new { symbol = put });
        var (european, american) = (r.GetProperty("european").GetDouble(), r.GetProperty("american").GetDouble());
        Assert.True(american > european + 0.01, $"american {american} vs european {european}");
        Assert.True(american >= 80 - 69.80 - 1e-9, "never below exercising now");
        Assert.Equal(american - european, r.GetProperty("earlyExercisePremium").GetDouble(), 12);
    }

    [Fact]
    public async Task CallWithoutDividendsHasNoEarlyExercisePremium()
    {
        var call = new OptionContract("TSLA", Expiries[2], 250, OptionRight.Call).Symbol; // TSLA pays no dividend
        var r = await PriceAsync(new { symbol = call });
        Assert.InRange(r.GetProperty("earlyExercisePremium").GetDouble(), -0.02, 0.02);
    }

    [Fact]
    public async Task EuropeanMatchesThePricingEndpointAtTheSameVol()
    {
        var call = new OptionContract("AAPL", Expiries[1], 230, OptionRight.Call).Symbol;
        var client = _factory.CreateClient();
        var bs = await (await client.PostAsJsonAsync("/api/pricing", new { symbol = call, vol = 0.3 }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var r = await PriceAsync(new { symbol = call, vol = 0.3 });
        Assert.Equal(0.3, r.GetProperty("vol").GetDouble());
        Assert.Equal(bs.GetProperty("price").GetDouble(), r.GetProperty("european").GetDouble(), 10);
        Assert.Equal(bs.GetProperty("timeToExpiry").GetDouble(), r.GetProperty("timeToExpiry").GetDouble(), 12);
    }

    [Fact]
    public async Task DefaultsToTheSmileVol()
    {
        var put = new OptionContract("SPY", Expiries[1], 560, OptionRight.Put).Symbol;
        double smile;
        using (var scope = _factory.Services.CreateScope())
        {
            var market = scope.ServiceProvider.GetRequiredService<MarketDataService>();
            smile = market.SmileVol(market.GetUnderlying("SPY"), 560, Expiries[1]);
        }
        var r = await PriceAsync(new { symbol = put });
        Assert.Equal(smile, r.GetProperty("vol").GetDouble(), 12);
        Assert.Equal(400, r.GetProperty("steps").GetInt32());
    }

    [Fact]
    public async Task RejectsStocksUnknownsAndUnlistedExpiries()
    {
        var client = _factory.CreateClient();
        var unlisted = new OptionContract("AAPL", new DateOnly(2026, 10, 30), 230, OptionRight.Call).Symbol;
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await client.PostAsJsonAsync("/api/pricing/american", new { symbol = "AAPL" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PostAsJsonAsync("/api/pricing/american", new { symbol = "NOPE" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await client.PostAsJsonAsync("/api/pricing/american", new { symbol = unlisted })).StatusCode);
    }
}
