using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class VegaByExpiryTests : IDisposable
{
    private static readonly IReadOnlyList<DateOnly> Expiries = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 4);
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static string Option(string underlying, int expiry, decimal strike, OptionRight right) =>
        new OptionContract(underlying, Expiries[expiry], strike, right).Symbol;

    private IReadOnlyList<Exposure> Exposures()
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PortfolioService>().Exposures();
    }

    [Fact]
    public void SumsOptionVegaPerExpiryNearestFirst()
    {
        _factory.AddTrades(
            (Option("AAPL", 3, 230, OptionRight.Call), Side.Buy, 20, 12.00m),
            (Option("KO", 1, 70, OptionRight.Put), Side.Sell, 30, 1.50m),
            (Option("SPY", 1, 580, OptionRight.Call), Side.Buy, 10, 12.00m),
            ("AAPL", Side.Buy, 500, 228.50m));
        var exposures = Exposures();
        var model = new RiskViewModel(exposures, new Dictionary<string, GreekTotals>(), GreekTotals.Sum(exposures),
            new RiskLimits(), null);

        Assert.Equal([Expiries[1], Expiries[3]], model.VegaByExpiry.Select(b => b.Expiry));
        var nov = exposures.Where(e => e.Symbol.Contains(Expiries[1].ToString("yyMMdd"))).Sum(e => e.Vega);
        Assert.Equal(nov, model.VegaByExpiry[0].Vega, 9);
        Assert.Equal(exposures.Where(e => e.Symbol.Length > 6).Sum(e => e.Vega), model.VegaByExpiry.Sum(b => b.Vega), 9);
    }

    [Fact]
    public async Task RiskPageShowsATableRowPerExpiry()
    {
        _factory.AddTrades(
            (Option("MSFT", 0, 430, OptionRight.Call), Side.Buy, 10, 5.00m),
            (Option("MSFT", 2, 430, OptionRight.Call), Side.Sell, 10, 15.00m));
        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        var table = Regex.Match(html, "<table[^>]*id=\"vega-by-expiry\">(.*?)</table>", RegexOptions.Singleline).Value;
        var dates = Regex.Matches(table, @"<td>(\d{4}-\d{2}-\d{2})</td>").Select(m => m.Groups[1].Value);
        Assert.Equal([$"{Expiries[0]:yyyy-MM-dd}", $"{Expiries[2]:yyyy-MM-dd}"], dates);
        Assert.Contains("class=\"num neg\"", table); // the short December calls
    }

    [Fact]
    public async Task StockOnlyBookHasNoTable()
    {
        _factory.AddTrades(("AAPL", Side.Buy, 100, 228.50m));
        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        Assert.DoesNotContain("vega-by-expiry", html);
    }
}
