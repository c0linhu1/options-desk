using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class ScenarioWorstCaseTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static ScenarioGrid Grid(params double[][] pnl) =>
        new("AAPL", 228.50m, [-0.05, 0, 0.05], [-0.05, 0.05], pnl);

    [Fact]
    public void FindsTheLowestCell()
    {
        var worst = ScenarioWorstCase.Of(Grid([10, -40, 5], [-70, 0, 20]))!;
        Assert.Equal((1, 0, -70.0, 0.05, -0.05), (worst.VolIndex, worst.SpotIndex, worst.Pnl, worst.VolShock, worst.SpotShock));
    }

    [Fact]
    public void NoLossMeansNoWorstCase()
    {
        Assert.Null(ScenarioWorstCase.Of(Grid([10, 0, 5], [0, 0, 20])));
    }

    [Fact]
    public void TiesGoToTheFirstCell()
    {
        var worst = ScenarioWorstCase.Of(Grid([0, -40, 0], [-40, 0, 0]))!;
        Assert.Equal((0, 1), (worst.VolIndex, worst.SpotIndex));
    }

    // Long calls lose most when spot falls, short calls when it rises. Two days from expiry the vol shock
    // barely moves those cells, so the line is checked against whichever vol row the grid has as worst.
    [Theory]
    [InlineData("Buy", "spot -10%,")]
    [InlineData("Sell", "spot +10%,")]
    public async Task RiskPageMarksAndNamesTheWorstCase(string side, string spot)
    {
        var client = await _factory.TradingClientAsync();
        var call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
        ScenarioGrid grid;
        using (var scope = _factory.Services.CreateScope())
        {
            var mid = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(call).Mid;
            Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(call, side, 10, mid)).StatusCode);
        }
        using (var scope = _factory.Services.CreateScope())
            grid = scope.ServiceProvider.GetRequiredService<PortfolioService>().Scenarios("AAPL");

        var html = await client.GetStringAsync("/Risk?underlying=AAPL");
        var worst = grid.Pnl.SelectMany(row => row).Min();
        var cell = ScenarioWorstCase.Of(grid)!;
        var vol = $"vol {(cell.VolShock > 0 ? "+" : "")}{Fmt.Num(cell.VolShock * 100)} pts";
        Assert.Single(Regex.Matches(html, "class=\"[a-z]* ?worst\""));
        Assert.Contains($"<td class=\"neg worst\">{Fmt.Money(worst)}</td>", html);
        // Decoded: Razor writes the "+" of a positive shock as &#x2B;
        var caption = WebUtility.HtmlDecode(Regex.Replace(Regex.Match(html, "<p[^>]*id=\"scenario-worst\">(.*?)</p>",
            RegexOptions.Singleline).Groups[1].Value, @"\s+", " "));
        Assert.Contains(Fmt.Money(worst), caption);
        Assert.Contains(spot, caption);
        Assert.Contains(vol, caption);
    }

    [Fact]
    public async Task FlatBookHasNoWorstCaseLine()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        Assert.DoesNotContain("scenario-worst", html);
    }
}
