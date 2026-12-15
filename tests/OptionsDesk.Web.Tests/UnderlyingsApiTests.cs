using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class UnderlyingsApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task ListsEveryUnderlyingBySymbol()
    {
        var list = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/underlyings");
        var symbols = list.EnumerateArray().Select(u => u.GetProperty("symbol").GetString()!).ToList();
        Assert.Equal(["AAPL", "JPM", "KO", "MSFT", "NVDA", "SPY", "TSLA", "XOM"], symbols);
    }

    [Fact]
    public async Task OneUnderlyingCarriesTheDashboardsAtmVol()
    {
        var aapl = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/underlyings/aapl");
        Assert.Equal("AAPL", aapl.GetProperty("symbol").GetString());
        Assert.Equal("Technology", aapl.GetProperty("sector").GetString());
        Assert.Equal(228.50m, aapl.GetProperty("spot").GetDecimal());
        Assert.Equal(0.0045, aapl.GetProperty("dividendYield").GetDouble());
        Assert.Equal(Front.ToString("yyyy-MM-dd"), aapl.GetProperty("frontExpiry").GetString());

        using var scope = _factory.Services.CreateScope();
        var market = scope.ServiceProvider.GetRequiredService<MarketDataService>();
        var u = market.GetUnderlying("AAPL");
        Assert.Equal(market.SmileVol(u, u.Spot, Front), aapl.GetProperty("atmVol").GetDouble());
    }

    [Fact]
    public async Task UnknownUnderlyingIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/api/underlyings/NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
