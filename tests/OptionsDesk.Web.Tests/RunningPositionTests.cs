using System.Text.RegularExpressions;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class RunningPositionTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static Trade T(int id, string symbol, Side side, int quantity) => new()
    {
        Id = id,
        Symbol = symbol,
        Underlying = symbol,
        Side = side,
        Quantity = quantity,
        Price = 100m,
        Multiplier = 1,
        Trader = "trader1",
        Account = "ACCT1",
    };

    [Fact]
    public void BuildsUpClosesAndFlips()
    {
        var after = RunningPosition.After(
        [
            T(1, "AAPL", Side.Buy, 100),
            T(2, "AAPL", Side.Buy, 50),
            T(3, "AAPL", Side.Sell, 150),
            T(4, "AAPL", Side.Sell, 40),
        ]);
        Assert.Equal([100, 150, 0, -40], new[] { 1, 2, 3, 4 }.Select(id => after[id]));
    }

    [Fact]
    public void KeepsEachSymbolSeparate()
    {
        var after = RunningPosition.After([T(1, "AAPL", Side.Buy, 100), T(2, "KO", Side.Sell, 30), T(3, "AAPL", Side.Sell, 20)]);
        Assert.Equal((100, -30, 80), (after[1], after[2], after[3]));
    }

    [Fact]
    public void EmptyBlotter() => Assert.Empty(RunningPosition.After([]));

    [Fact]
    public async Task BlotterShowsThePositionColumn()
    {
        _factory.AddTrades(("AAPL", Side.Buy, 1_200, 228.50m), ("KO", Side.Sell, 300, 69.80m));

        var html = await _factory.CreateClient().GetStringAsync("/Trades");
        Assert.Contains("Position after</th>", html);
        Assert.Matches(new Regex(@"AAPL</td>(?:(?!</tr>).)*<td class=""num"">1,200</td>\s*<td>trader1", RegexOptions.Singleline), html);
        Assert.Matches(new Regex(@"KO</td>(?:(?!</tr>).)*<td class=""num"">-300</td>\s*<td>trader1", RegexOptions.Singleline), html);
    }
}
