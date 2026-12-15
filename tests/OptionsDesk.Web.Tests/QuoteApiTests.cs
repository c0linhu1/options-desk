using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class QuoteApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> Get(string symbol) =>
        _factory.CreateClient().GetAsync($"/api/quote/{Uri.EscapeDataString(symbol)}");

    [Fact]
    public async Task OptionQuoteMatchesTheChain()
    {
        var contract = new OptionContract("AAPL", Front, 230, OptionRight.Put);
        var body = await (await Get(contract.Symbol)).Content.ReadFromJsonAsync<JsonElement>();

        OptionQuote chain;
        using (var scope = _factory.Services.CreateScope())
        {
            var market = scope.ServiceProvider.GetRequiredService<MarketDataService>();
            chain = market.Chain(market.GetUnderlying("AAPL"), Front).Single(r => r.Strike == 230).Put;
        }
        Assert.Equal(contract.Symbol, body.GetProperty("symbol").GetString());
        Assert.Equal("AAPL", body.GetProperty("underlying").GetString());
        Assert.True(body.GetProperty("isOption").GetBoolean());
        Assert.Equal(100, body.GetProperty("multiplier").GetInt32());
        Assert.Equal(chain.Mid, body.GetProperty("mid").GetDecimal());
        Assert.Equal(chain.Delta, body.GetProperty("delta").GetDouble());
        Assert.Equal(chain.Gamma, body.GetProperty("gamma").GetDouble());
        Assert.Equal(chain.Vega, body.GetProperty("vega").GetDouble());
        Assert.Equal(chain.Theta, body.GetProperty("theta").GetDouble());
        Assert.True(chain.Delta < 0, "a put's delta is negative");
    }

    [Fact]
    public async Task CompactOccSymbolResolvesToThePaddedOne()
    {
        var contract = new OptionContract("KO", Front, 70, OptionRight.Call);
        var body = await (await Get(contract.Symbol.Replace(" ", ""))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(contract.Symbol, body.GetProperty("symbol").GetString());
    }

    [Fact]
    public async Task StockQuoteIsSpotWithDeltaOne()
    {
        var body = await (await Get("msft")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("MSFT", body.GetProperty("symbol").GetString());
        Assert.False(body.GetProperty("isOption").GetBoolean());
        Assert.Equal(1, body.GetProperty("multiplier").GetInt32());
        Assert.Equal(432.10m, body.GetProperty("mid").GetDecimal());
        Assert.Equal(1.0, body.GetProperty("delta").GetDouble());
        Assert.Equal(0.0, body.GetProperty("vega").GetDouble());
    }

    [Theory]
    [InlineData("NOPE", HttpStatusCode.NotFound)]
    [InlineData("NOPE  261120C00230000", HttpStatusCode.NotFound)]
    [InlineData("AAPL  261030C00230000", HttpStatusCode.BadRequest)] // a Friday, but not a listed expiry
    [InlineData("AAPL  261340C00230000", HttpStatusCode.BadRequest)] // month 13
    public async Task BadSymbolsAreRejected(string symbol, HttpStatusCode expected)
    {
        Assert.Equal(expected, (await Get(symbol)).StatusCode);
    }
}
