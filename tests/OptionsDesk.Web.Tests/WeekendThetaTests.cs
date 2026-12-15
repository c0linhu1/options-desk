using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class WeekendThetaTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static RiskViewModel WithTheta(double theta) =>
        new([], new Dictionary<string, GreekTotals>(), new GreekTotals(0, 0, 0, theta), new RiskLimits(), null);

    [Fact]
    public void WeekendThetaIsThreeDaysOfDecay()
    {
        Assert.Equal(-30, WithTheta(-3650).WeekendTheta, 6);
        Assert.Equal(0, WithTheta(0).WeekendTheta);
    }

    [Fact]
    public void ShortOptionsEarnThetaOverTheWeekend()
    {
        Assert.True(WithTheta(1825).WeekendTheta > 0);
    }

    [Fact]
    public async Task RiskPageShowsWeekendTheta()
    {
        var client = await _factory.TradingClientAsync();
        var call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
        decimal mid;
        using (var scope = _factory.Services.CreateScope())
            mid = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(call).Mid;
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(call, "Buy", 10, mid)).StatusCode);

        var html = await client.GetStringAsync("/Risk");
        Assert.Contains("Weekend (Fri to Mon):", html);
    }
}
