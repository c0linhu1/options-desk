using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class PositionsApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string Call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task EmptyBookHasNoPositionsAndZeroTotals()
    {
        var body = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/positions");
        Assert.Equal(0, body.GetProperty("positions").GetArrayLength());
        Assert.Equal(0m, body.GetProperty("totalMarketValue").GetDecimal());
        Assert.Equal(0m, body.GetProperty("totalRealized").GetDecimal());
        Assert.Equal(0m, body.GetProperty("totalUnrealized").GetDecimal());
    }

    [Fact]
    public async Task ReturnsWhatThePositionsPageShows()
    {
        var client = await _factory.TradingClientAsync();
        decimal mid;
        using (var scope = _factory.Services.CreateScope())
            mid = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(Call).Mid;
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync(Call, "Buy", 10, mid)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Buy", 200, 228.00m)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Sell", 50, 229.00m)).StatusCode);

        IReadOnlyList<PositionRow> expected;
        using (var scope = _factory.Services.CreateScope())
            expected = scope.ServiceProvider.GetRequiredService<PortfolioService>().Positions();

        var body = await client.GetFromJsonAsync<JsonElement>("/api/positions");
        var rows = body.GetProperty("positions").EnumerateArray().ToList();
        Assert.Equal(expected.Select(p => p.Symbol), rows.Select(r => r.GetProperty("symbol").GetString()));

        var stock = rows.Single(r => r.GetProperty("symbol").GetString() == "AAPL");
        Assert.Equal(150, stock.GetProperty("quantity").GetInt32());
        Assert.Equal(1, stock.GetProperty("multiplier").GetInt32());
        Assert.Equal(228.00m, stock.GetProperty("averagePrice").GetDecimal());
        Assert.Equal(50m, stock.GetProperty("realizedPnl").GetDecimal());
        var option = rows.Single(r => r.GetProperty("symbol").GetString() == Call);
        Assert.Equal(100, option.GetProperty("multiplier").GetInt32());

        Assert.Equal(expected.Sum(p => p.MarketValue), body.GetProperty("totalMarketValue").GetDecimal());
        Assert.Equal(50m, body.GetProperty("totalRealized").GetDecimal());
        Assert.Equal(expected.Sum(p => p.UnrealizedPnl), body.GetProperty("totalUnrealized").GetDecimal());
    }
}
