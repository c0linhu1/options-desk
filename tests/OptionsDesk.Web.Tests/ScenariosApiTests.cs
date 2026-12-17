using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class ScenariosApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string Call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static double[] Doubles(JsonElement e) => e.EnumerateArray().Select(x => x.GetDouble()).ToArray();

    [Fact]
    public async Task LabelsTheShocksLikeTheRiskPage()
    {
        var s = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/scenarios/aapl");
        Assert.Equal("AAPL", s.GetProperty("underlying").GetString());
        Assert.Equal(228.50m, s.GetProperty("spot").GetDecimal());
        Assert.Equal(PortfolioService.SpotShocks, Doubles(s.GetProperty("spotShocks")));
        Assert.Equal([-5.0, 0, 5], Doubles(s.GetProperty("volShockPoints")));
    }

    [Fact]
    public async Task NoPositionsMeansAFlatGridAndNoWorstCase()
    {
        var s = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/scenarios/KO");
        Assert.All(s.GetProperty("pnl").EnumerateArray().SelectMany(r => r.EnumerateArray()), c => Assert.Equal(0, c.GetDouble()));
        Assert.Equal(JsonValueKind.Null, s.GetProperty("worst").ValueKind);
    }

    [Fact]
    public async Task GridAndWorstCaseMatchThePortfolio()
    {
        _factory.AddTrades((Call, Side.Buy, 10, 4.00m));
        ScenarioGrid grid;
        using (var scope = _factory.Services.CreateScope())
            grid = scope.ServiceProvider.GetRequiredService<PortfolioService>().Scenarios("AAPL");

        var s = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/scenarios/AAPL");
        var pnl = s.GetProperty("pnl").EnumerateArray().Select(Doubles).ToArray();
        Assert.Equal(grid.VolShocks.Count, pnl.Length);
        for (var i = 0; i < pnl.Length; i++)
            Assert.Equal(grid.Pnl[i], pnl[i]);

        var worst = s.GetProperty("worst");
        var min = grid.Pnl.SelectMany(r => r).Min();
        Assert.Equal(min, worst.GetProperty("pnl").GetDouble());
        Assert.Equal(-0.10, worst.GetProperty("spotShock").GetDouble()); // long calls lose most when spot falls
        Assert.Contains(worst.GetProperty("volShockPoints").GetDouble(), new[] { -5.0, 0, 5 });
    }

    [Fact]
    public async Task UnknownUnderlyingIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/api/scenarios/NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
