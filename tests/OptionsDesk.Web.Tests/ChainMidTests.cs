using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class ChainMidTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData(4.05, 4.20, "4.125")]
    [InlineData(1.10, 1.15, "1.125")]
    [InlineData(0.00, 0.01, "0.005")]
    [InlineData(2.00, 2.10, "2.05")]
    [InlineData(12.30, 12.50, "12.40")]
    public void MidKeepsTheHalfTick(decimal bid, decimal ask, string expected) =>
        Assert.Equal(expected, Fmt.Mid((bid + ask) / 2));

    [Fact]
    public async Task EveryRowShowsTheCallAndPutMid()
    {
        var front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
        IReadOnlyList<ChainRow> rows;
        using (var scope = _factory.Services.CreateScope())
        {
            var market = scope.ServiceProvider.GetRequiredService<MarketDataService>();
            rows = market.Chain(market.GetUnderlying("AAPL"), front);
        }

        var html = await _factory.CreateClient().GetStringAsync("/Chain/AAPL");
        Assert.Equal(2, Regex.Matches(html, "<th class=\"num\">Mid</th>").Count);
        var mids = Regex.Matches(html, "<td class=\"num mid[^\"]*\">([^<]*)</td>").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(rows.SelectMany(r => new[] { Fmt.Mid(r.Call.Mid), Fmt.Mid(r.Put.Mid) }), mids);
    }
}
