using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class ForwardsApiTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<JsonElement> GetAsync(string symbol) =>
        _factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/forwards/{symbol}");

    [Fact]
    public async Task OnePointPerListedExpiry()
    {
        var curve = await GetAsync("ko");
        Assert.Equal("KO", curve.GetProperty("symbol").GetString());
        Assert.Equal(0.04, curve.GetProperty("rate").GetDouble());
        Assert.Equal(0.028, curve.GetProperty("dividendYield").GetDouble());
        var points = curve.GetProperty("forwards").EnumerateArray().ToList();
        Assert.Equal(["2026-10-16", "2026-11-20", "2026-12-18", "2027-01-15"], points.Select(p => p.GetProperty("expiry").GetString()));
        Assert.Equal([2, 37, 65, 93], points.Select(p => p.GetProperty("days").GetInt32()));
    }

    [Theory]
    [InlineData("KO", 69.80, 0.028)] // yield below the rate: forward above spot
    [InlineData("XOM", 118.30, 0.033)]
    [InlineData("TSLA", 251.20, 0.0)]
    public async Task ForwardIsSpotCarriedAtRateLessDividends(string symbol, double spot, double div)
    {
        foreach (var p in (await GetAsync(symbol)).GetProperty("forwards").EnumerateArray())
        {
            var t = p.GetProperty("days").GetInt32() / 365.0;
            Assert.Equal(t, p.GetProperty("timeToExpiry").GetDouble(), 12);
            Assert.Equal(spot * Math.Exp((0.04 - div) * t), p.GetProperty("forward").GetDouble(), 9);
            Assert.True(p.GetProperty("forward").GetDouble() > spot);
        }
    }

    [Fact]
    public async Task AgreesWithPutCallParityOnTheChain()
    {
        // C - P = (F - K) e^(-rt) for European prices at the same vol.
        var expiry = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 3)[2];
        var curve = await GetAsync("JPM");
        var point = curve.GetProperty("forwards").EnumerateArray().Single(p => p.GetProperty("expiry").GetString() == $"{expiry:yyyy-MM-dd}");
        var (forward, t) = (point.GetProperty("forward").GetDouble(), point.GetProperty("timeToExpiry").GetDouble());

        var client = _factory.CreateClient();
        async Task<double> Price(OptionRight right) =>
            (await (await client.PostAsJsonAsync("/api/pricing",
                new { symbol = new OptionContract("JPM", expiry, 220, right).Symbol, vol = 0.25 }))
                .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("price").GetDouble();

        var parity = await Price(OptionRight.Call) - await Price(OptionRight.Put);
        Assert.Equal((forward - 220) * Math.Exp(-0.04 * t), parity, 8);
    }

    [Fact]
    public async Task UnknownUnderlyingIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/api/forwards/NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
