using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class ContractLabelTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("AAPL  261120C00230000", "AAPL 20 Nov 26 230 C")]
    [InlineData("SPY   261218P00450000", "SPY 18 Dec 26 450 P")]
    [InlineData("msft261016c00440000", "MSFT 16 Oct 26 440 C")]
    public void OptionsReadAsUnderlyingExpiryStrikeAndRight(string symbol, string label)
    {
        Assert.Equal(label, ContractLabel.For(symbol));
        Assert.Equal(symbol, ContractLabel.Tooltip(symbol));
    }

    [Fact]
    public void StockKeepsItsTickerAndHasNoTooltip()
    {
        Assert.Equal("AAPL", ContractLabel.For("AAPL"));
        Assert.Null(ContractLabel.Tooltip("AAPL"));
    }

    [Fact]
    public async Task TradesAndPositionsShowTheLabelWithTheSymbolInTheTooltip()
    {
        var client = await _factory.TradingClientAsync();
        var call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
        decimal mid;
        using (var scope = _factory.Services.CreateScope())
            mid = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(call).Mid;
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(call, "Buy", 10, mid)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Buy", 100, 228.50m)).StatusCode);

        var cell = $"<td title=\"{call}\" data-value=\"{call}\">AAPL 16 Oct 26 230 C</td>";
        foreach (var page in new[] { "/Trades", "/Positions" })
        {
            var html = await client.GetStringAsync(page);
            Assert.Contains(cell, html);
            Assert.Contains("<td data-value=\"AAPL\">AAPL</td>", html);
        }
    }
}
