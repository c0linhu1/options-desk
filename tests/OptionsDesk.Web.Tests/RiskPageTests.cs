using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class RiskPageTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string Call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("Buy")]
    [InlineData("Sell")] // short vega counts against the limit too
    public async Task VegaCardShowsTheShareOfTheLimitUsed(string side)
    {
        var client = await _factory.TradingClientAsync();
        decimal mid;
        using (var scope = _factory.Services.CreateScope())
            mid = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(Call).Mid;
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(Call, side, 100, mid)).StatusCode);

        double vega, limit;
        using (var scope = _factory.Services.CreateScope())
        {
            vega = GreekTotals.Sum(scope.ServiceProvider.GetRequiredService<PortfolioService>().Exposures()).Vega;
            limit = scope.ServiceProvider.GetRequiredService<RiskLimits>().MaxPortfolioVega;
        }
        Assert.Equal(side == "Buy", vega > 0);

        var html = await client.GetStringAsync("/Risk");
        Assert.Contains($"{Fmt.Pct(Math.Abs(vega) / limit)} of limit used", html);
    }
}
