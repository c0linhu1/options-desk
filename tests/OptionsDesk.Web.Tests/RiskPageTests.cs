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

    [Fact]
    public async Task EveryColumnHeaderHasText()
    {
        _factory.AddTrades((Call, Side.Buy, 10, 5.00m));

        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        Assert.Contains("<th><span class=\"visually-hidden\">Scenarios link</span></th>", html);
        Assert.DoesNotContain("<th></th>", html);
    }

    [Theory]
    [InlineData("Buy")]
    [InlineData("Sell")] // short vega counts against the limit too
    public async Task VegaCardShowsTheShareOfTheLimitUsed(string side)
    {
        _factory.AddTrades((Call, Enum.Parse<Side>(side), 100, 5.00m));

        double vega, limit;
        using (var scope = _factory.Services.CreateScope())
        {
            vega = GreekTotals.Sum(scope.ServiceProvider.GetRequiredService<PortfolioService>().Exposures()).Vega;
            limit = scope.ServiceProvider.GetRequiredService<RiskLimits>().MaxPortfolioVega;
        }
        Assert.Equal(side == "Buy", vega > 0);

        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        Assert.Contains($"{Fmt.Pct(Math.Abs(vega) / limit)} of limit used", html);
    }
}
