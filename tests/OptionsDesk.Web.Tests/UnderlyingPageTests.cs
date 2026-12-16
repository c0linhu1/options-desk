using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class UnderlyingPageTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static List<string[]> Rows(string html)
    {
        var table = Regex.Match(html, "<table[^>]*id=\"term-structure\">.*?<tbody>(.*?)</tbody>", RegexOptions.Singleline);
        return Regex.Matches(table.Groups[1].Value, "<tr>(.*?)</tr>", RegexOptions.Singleline)
            .Select(r => Regex.Matches(r.Groups[1].Value, "<td[^>]*>(.*?)</td>", RegexOptions.Singleline)
                .Select(c => Regex.Replace(c.Groups[1].Value, "<[^>]+>|\\s+", " ").Trim()).ToArray())
            .ToList();
    }

    [Fact]
    public async Task ShowsEveryListedExpiry()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Underlyings/AAPL");
        var expiries = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 4);
        var rows = Rows(html);

        Assert.Equal(expiries.Select(e => e.ToString("yyyy-MM-dd ddd", CultureInfo.InvariantCulture)),
            rows.Select(r => r[0]));
        Assert.Equal(expiries.Select(e => (e.DayNumber - DeskFactory.AsOf.DayNumber).ToString()), rows.Select(r => r[1]));
        Assert.Contains("Apple Inc.", html);
    }

    [Fact]
    public async Task ForwardCarriesSpotAtTheRateLessTheDividendYield()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Underlyings/KO");
        var front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
        var t = MarketCalendar.YearFraction(DeskFactory.AsOf, front);
        Assert.Equal(Fmt.Price((decimal)(69.80 * Math.Exp((0.04 - 0.028) * t))), Rows(html)[0][2]);
    }

    [Fact]
    public async Task ExpectedMoveGrowsWithTimeToExpiry()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Underlyings/SPY");
        var moves = Regex.Matches(html, "data-value=\"([0-9.]+)\"")
            .Select(m => double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();
        Assert.Equal(4, moves.Count);
        Assert.All(moves, m => Assert.True(m > 0));
        Assert.Equal(moves.Order(), moves);
    }

    [Fact]
    public async Task UnknownUnderlyingIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/Underlyings/NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DashboardLinksToEachUnderlying()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        Assert.Contains("href=\"/Underlyings/MSFT\"", html);
    }
}
