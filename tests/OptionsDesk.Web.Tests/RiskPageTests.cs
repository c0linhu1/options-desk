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

    [Theory]
    [InlineData("Buy")]
    [InlineData("Sell")]
    public async Task RhoCardShowsTheBookRho(string side)
    {
        var client = await _factory.TradingClientAsync();
        decimal mid;
        double perShare;
        using (var scope = _factory.Services.CreateScope())
        {
            var market = scope.ServiceProvider.GetRequiredService<MarketDataService>();
            mid = market.Resolve(Call).Mid;
            var c = OptionContract.Parse(Call);
            var u = market.GetUnderlying(c.Underlying);
            perShare = BlackScholes.Greeks(c.Right, (double)u.Spot, (double)c.Strike, market.TimeToExpiry(c.Expiry),
                market.SmileVol(u, c.Strike, c.Expiry), market.Rate, u.DividendYield).Rho;
        }
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(Call, side, 100, mid)).StatusCode);

        // 100 contracts of 100 shares; Black-Scholes already gives rho per 1% move in rates
        var expected = (side == "Buy" ? 1 : -1) * 100 * 100 * perShare;
        Assert.Equal(side == "Buy", expected > 0); // a call gains when rates rise

        double rho;
        using (var scope = _factory.Services.CreateScope())
            rho = GreekTotals.Sum(scope.ServiceProvider.GetRequiredService<PortfolioService>().Exposures()).Rho;
        Assert.Equal(expected, rho, 6);

        var html = await client.GetStringAsync("/Risk");
        Assert.Contains($"id=\"rho-total\">{Fmt.Money(expected)}</div>", html);
    }
}
