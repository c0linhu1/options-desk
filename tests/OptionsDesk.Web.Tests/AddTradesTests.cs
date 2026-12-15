using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

/// <summary>DeskFactory.AddTrades must leave the same rows as booking does, or tests using it prove less.</summary>
public class AddTradesTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("AAPL")]
    [InlineData("option")]
    public async Task WritesTheRowBookingWould(string instrument)
    {
        var symbol = instrument == "AAPL" ? "AAPL" : new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
        var client = await _factory.TradingClientAsync();
        decimal mid;
        using (var scope = _factory.Services.CreateScope())
            mid = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(symbol).Mid;
        var typed = symbol.ToLowerInvariant(); // both paths normalise the symbol
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(typed, "Buy", 10, mid)).StatusCode);
        _factory.AddTrades((typed, Side.Buy, 10, mid));

        using var check = _factory.Services.CreateScope();
        var rows = check.ServiceProvider.GetRequiredService<DeskDbContext>().Trades.AsNoTracking().OrderBy(t => t.Id)
            .ToList();
        Assert.Equal(2, rows.Count);
        var (booked, added) = (rows[0], rows[1]);
        Assert.Equal(
            (booked.Symbol, booked.Underlying, booked.Side, booked.Quantity, booked.Price, booked.Multiplier),
            (added.Symbol, added.Underlying, added.Side, added.Quantity, added.Price, added.Multiplier));
        Assert.Equal((booked.Trader, booked.Account, booked.TradeDate, booked.SettleDate),
            (added.Trader, added.Account, added.TradeDate, added.SettleDate));
    }

    [Fact]
    public void TradesShowUpAsPositions()
    {
        _factory.AddTrades(("KO", Side.Buy, 300, 69.00m), ("KO", Side.Sell, 100, 70.00m));

        using var scope = _factory.Services.CreateScope();
        var ko = Assert.Single(scope.ServiceProvider.GetRequiredService<PortfolioService>().Positions());
        Assert.Equal(("KO", 200, 100m), (ko.Symbol, ko.Quantity, ko.RealizedPnl));
    }
}
