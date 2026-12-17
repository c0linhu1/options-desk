using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class ImpliedVolBatchTests : IDisposable
{
    private static readonly IReadOnlyList<DateOnly> Expiries = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 2);
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static string Option(string underlying, decimal strike, OptionRight right, int expiry = 1) =>
        new OptionContract(underlying, Expiries[expiry], strike, right).Symbol;

    private async Task<decimal> PriceAtVolAsync(HttpClient client, string symbol, double vol)
    {
        var priced = await (await client.PostAsJsonAsync("/api/pricing", new { symbol, vol }))
            .Content.ReadFromJsonAsync<JsonElement>();
        return priced.GetProperty("price").GetDecimal();
    }

    [Fact]
    public async Task SolvesEachPriceInOrder()
    {
        var client = _factory.CreateClient();
        var call = Option("AAPL", 230, OptionRight.Call);
        var put = Option("KO", 67.5m, OptionRight.Put);
        var quotes = new[]
        {
            new { symbol = call, price = await PriceAtVolAsync(client, call, 0.30) },
            new { symbol = put, price = await PriceAtVolAsync(client, put, 0.18) },
            new { symbol = call.ToLowerInvariant(), price = await PriceAtVolAsync(client, call, 0.22) },
        };

        var response = await client.PostAsJsonAsync("/api/pricing/implied-vols", new { quotes });
        response.EnsureSuccessStatusCode();
        var results = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal([call, put, call], results.Select(r => r.GetProperty("symbol").GetString()));
        Assert.Equal(0.30, results[0].GetProperty("vol").GetDouble(), 6);
        Assert.Equal(0.18, results[1].GetProperty("vol").GetDouble(), 6);
        Assert.Equal(0.22, results[2].GetProperty("vol").GetDouble(), 6);
        Assert.Equal(quotes[1].price, results[1].GetProperty("price").GetDecimal());
    }

    [Fact]
    public async Task EmptyBatch()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/pricing/implied-vols", new { quotes = Array.Empty<object>() });
        response.EnsureSuccessStatusCode();
        Assert.Empty((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
    }

    [Fact]
    public async Task TooManyQuotesIsRejected()
    {
        var call = Option("AAPL", 230, OptionRight.Call);
        var quotes = Enumerable.Repeat(new { symbol = call, price = 5m }, 201);
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/pricing/implied-vols", new { quotes });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task StockOrUnknownSymbolFailsTheRequest()
    {
        var client = _factory.CreateClient();
        var stock = await client.PostAsJsonAsync("/api/pricing/implied-vols",
            new { quotes = new[] { new { symbol = "AAPL", price = 228.5m } } });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, stock.StatusCode);
        var unknown = await client.PostAsJsonAsync("/api/pricing/implied-vols",
            new { quotes = new[] { new { symbol = Option("ZZZZ", 50, OptionRight.Call), price = 1m } } });
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }
}
