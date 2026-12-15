using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class QuotesApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task OptionQuoteMatchesTheChain()
    {
        var call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
        var q = await _factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/quotes/{Uri.EscapeDataString(call)}");

        using var scope = _factory.Services.CreateScope();
        var expected = scope.ServiceProvider.GetRequiredService<MarketDataService>().Resolve(call).Mid;
        Assert.Equal(call, q.GetProperty("symbol").GetString());
        Assert.Equal(expected, q.GetProperty("mid").GetDecimal());
        Assert.True(q.GetProperty("bid").GetDecimal() < expected && expected < q.GetProperty("ask").GetDecimal());
    }

    [Fact]
    public async Task StockTradesAtSpot()
    {
        var q = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/quotes/AAPL");
        Assert.Equal(228.50m, q.GetProperty("bid").GetDecimal());
        Assert.Equal(228.50m, q.GetProperty("mid").GetDecimal());
        Assert.Equal(228.50m, q.GetProperty("ask").GetDecimal());
    }

    [Fact]
    public async Task UnknownSymbolIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/api/quotes/NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TicketHasTheMarketLine()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Chain/AAPL");
        Assert.Contains("id=\"ticket-use-mid\"", html);
    }
}
