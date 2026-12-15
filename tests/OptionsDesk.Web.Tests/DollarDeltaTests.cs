using System.Net;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class DollarDeltaTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public void IsDeltaTimesSpot()
    {
        var exposures = new[] { new Exposure("KO", "KO", -200, -200, 0, 0, 0) };
        var positions = new[] { new PositionRow("KO", "KO", -200, 1, 69.80m, 69.80m, -13_960m, 0, 0) };
        var deltas = DollarDelta.BySymbol(exposures, positions, _ => 69.80m);
        Assert.Equal(-13_960, deltas["KO"], 6);
    }

    [Fact]
    public async Task PositionsPageShowsEachPositionsDollarDeltaAndTheTotal()
    {
        var client = await _factory.TradingClientAsync();
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Buy", 100, 228.50m)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("KO", "Sell", 200, 69.80m)).StatusCode);

        var html = await client.GetStringAsync("/Positions");
        Assert.Contains("Delta ($)", html);
        Assert.Contains("<td class=\"num\" data-value=\"22850\">$22,850</td>", html);
        Assert.Contains("<td class=\"num\" data-value=\"-13960\">-$13,960</td>", html);
        Assert.Contains("<td class=\"num\">$8,890</td>", html);
    }
}
