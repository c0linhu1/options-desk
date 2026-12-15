using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class DashboardTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    /// <summary>(skew, straddle) as the dashboard row for this symbol carries them in data-value.</summary>
    private static (double Skew, double Straddle) Row(string html, string symbol)
    {
        var m = Regex.Match(html, $"<strong>{symbol}</strong>.*?data-value=\"([^\"]+)\".*?data-value=\"([^\"]+)\"",
            RegexOptions.Singleline);
        Assert.True(m.Success, $"no dashboard row for {symbol}");
        return (double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
            double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task EverySeededNameHasDownwardSkewAndAPositiveStraddle()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        foreach (var u in DbSeeder.DemoUnderlyings())
        {
            var (skew, straddle) = Row(html, u.Symbol);
            Assert.True(skew > 0, $"{u.Symbol}: the demo smiles all slope down, so 90% vol is above 110% vol");
            Assert.InRange(straddle, 0.0001, 0.5);
        }
    }

    [Fact]
    public async Task SkewIsTheSmileAt90LessTheSmileAt110()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        using var scope = _factory.Services.CreateScope();
        var market = scope.ServiceProvider.GetRequiredService<MarketDataService>();
        var u = market.GetUnderlying("MSFT");
        var spot = (double)u.Spot;
        var t = MarketCalendar.YearFraction(DeskFactory.AsOf, Front);
        var expected = u.Smile.Vol(spot, spot * 0.9, t, market.Rate, u.DividendYield)
                       - u.Smile.Vol(spot, spot * 1.1, t, market.Rate, u.DividendYield);
        Assert.Equal(expected, Row(html, "MSFT").Skew, 12);
    }

    [Fact]
    public async Task StraddleMatchesTheChainsAtTheMoneyQuotes()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/");
        var chain = await client.GetFromJsonAsync<JsonElement>("/api/chain/AAPL");
        var spot = chain.GetProperty("spot").GetDecimal();
        var atm = chain.GetProperty("rows").EnumerateArray().MinBy(r => Math.Abs(r.GetProperty("strike").GetDecimal() - spot));

        decimal Mid(string side) =>
            (atm.GetProperty(side).GetProperty("bid").GetDecimal() + atm.GetProperty(side).GetProperty("ask").GetDecimal()) / 2;

        Assert.Equal((double)((Mid("call") + Mid("put")) / spot), Row(html, "AAPL").Straddle, 12);
        Assert.Contains($"title=\"{atm.GetProperty("strike").GetDecimal():0.##} strike, {Front:yyyy-MM-dd}\"", html);
    }
}
