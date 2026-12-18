using System.Net;
using System.Text.RegularExpressions;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class BlotterSymbolFilterTests : IDisposable
{
    private static readonly IReadOnlyList<DateOnly> Expiries = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 2);
    private static readonly string Call230 = new OptionContract("AAPL", Expiries[1], 230, OptionRight.Call).Symbol;
    private static readonly string Call235 = new OptionContract("AAPL", Expiries[1], 235, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public BlotterSymbolFilterTests() =>
        _factory.AddTrades(
            ("AAPL", Side.Buy, 100, 228.50m),
            (Call230, Side.Buy, 5, 9.00m),
            (Call230, Side.Sell, 2, 9.50m),
            (Call235, Side.Buy, 3, 7.00m),
            ("KO", Side.Sell, 50, 69.80m));

    public void Dispose() => _factory.Dispose();

    private async Task<List<string>> SymbolsAsync(string query)
    {
        var html = await _factory.CreateClient().GetStringAsync($"/Trades{query}");
        return Regex.Matches(html, "<td class=\"font-monospace\">([^<]+)</td>").Select(m => m.Groups[1].Value).ToList();
    }

    [Theory]
    [InlineData("AAPL")]
    [InlineData("aapl")]
    [InlineData("%20AAPL%20")]
    public async Task StockTicker(string symbol) => Assert.Equal(["AAPL"], await SymbolsAsync($"?symbol={symbol}"));

    [Fact]
    public async Task OneOptionContract()
    {
        var symbols = await SymbolsAsync($"?symbol={Uri.EscapeDataString(Call230)}");
        Assert.Equal([Call230, Call230], symbols);
    }

    [Fact]
    public async Task CombinesWithTheOtherFilters()
    {
        Assert.Empty(await SymbolsAsync("?symbol=KO&underlying=AAPL"));
        Assert.Equal(["KO"], await SymbolsAsync("?symbol=ko&trader=trader1"));
    }

    [Fact]
    public async Task BlankOrUnknownSymbol()
    {
        Assert.Equal(5, (await SymbolsAsync("?symbol=")).Count);
        Assert.Empty(await SymbolsAsync("?symbol=MSFT"));
    }

    [Fact]
    public async Task TheBoxKeepsWhatWasTyped()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Trades?symbol=aapl");
        Assert.Contains("name=\"symbol\" placeholder=\"Symbol\" value=\"aapl\"", html);
        Assert.Equal(HttpStatusCode.OK, (await _factory.CreateClient().GetAsync("/Trades?symbol=%3Cb%3E")).StatusCode);
    }
}
