using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class RiskApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<JsonElement> GetAsync() => _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/risk");

    [Fact]
    public async Task FlatBook()
    {
        var risk = await GetAsync();
        Assert.Empty(risk.GetProperty("underlyings").EnumerateArray());
        Assert.Equal(0, risk.GetProperty("delta").GetDouble());
        Assert.Equal(0, risk.GetProperty("vegaLimitUsed").GetDouble());
    }

    [Fact]
    public async Task ShortStockUsesTheDeltaLimitLikeALongWould()
    {
        _factory.AddTrades(("KO", Side.Sell, 20_000, 69.80m));
        var ko = Assert.Single((await GetAsync()).GetProperty("underlyings").EnumerateArray());
        Assert.Equal("KO", ko.GetProperty("underlying").GetString());
        Assert.Equal(-20_000, ko.GetProperty("delta").GetDouble());
        Assert.Equal(0.2, ko.GetProperty("deltaLimitUsed").GetDouble(), 10);
    }

    [Fact]
    public async Task MatchesTheBookAndListsUnderlyingsInOrder()
    {
        var call = new OptionContract("MSFT", Front, 430, OptionRight.Call).Symbol;
        var put = new OptionContract("AAPL", Front, 225, OptionRight.Put).Symbol;
        _factory.AddTrades((call, Side.Buy, 50, 6.00m), (put, Side.Sell, 20, 2.00m), ("AAPL", Side.Buy, 300, 228.50m));

        Dictionary<string, GreekTotals> expected;
        GreekTotals totals;
        using (var scope = _factory.Services.CreateScope())
        {
            var portfolio = scope.ServiceProvider.GetRequiredService<PortfolioService>();
            var exposures = portfolio.Exposures();
            expected = portfolio.ByUnderlying(exposures).ToDictionary();
            totals = GreekTotals.Sum(exposures);
        }

        var risk = await GetAsync();
        var rows = risk.GetProperty("underlyings").EnumerateArray().ToList();
        Assert.Equal(["AAPL", "MSFT"], rows.Select(r => r.GetProperty("underlying").GetString()));
        foreach (var row in rows)
        {
            var g = expected[row.GetProperty("underlying").GetString()!];
            Assert.Equal(g.Delta, row.GetProperty("delta").GetDouble(), 9);
            Assert.Equal(g.Gamma, row.GetProperty("gamma").GetDouble(), 9);
            Assert.Equal(g.Vega, row.GetProperty("vega").GetDouble(), 9);
            Assert.Equal(g.Theta, row.GetProperty("theta").GetDouble(), 9);
            Assert.Equal(Math.Abs(g.Delta) / 100_000, row.GetProperty("deltaLimitUsed").GetDouble(), 12);
        }
        Assert.Equal(totals.Vega, risk.GetProperty("vega").GetDouble(), 9);
        Assert.Equal(Math.Abs(totals.Vega) / 50_000, risk.GetProperty("vegaLimitUsed").GetDouble(), 12);
    }

    [Theory]
    [InlineData("Buy")]
    [InlineData("Sell")]
    public async Task VegaLimitUsedIsTheSameShareEitherWay(string side)
    {
        var call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
        _factory.AddTrades((call, Enum.Parse<Side>(side), 100, 5.00m));
        var risk = await GetAsync();
        Assert.Equal(side == "Buy", risk.GetProperty("vega").GetDouble() > 0);
        Assert.Equal(Math.Abs(risk.GetProperty("vega").GetDouble()) / 50_000, risk.GetProperty("vegaLimitUsed").GetDouble(), 12);
        Assert.True(risk.GetProperty("vegaLimitUsed").GetDouble() > 0);
    }
}
