using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class PricingVolRangeTests : IDisposable
{
    private static readonly DateOnly Expiry = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 2)[1];
    private static readonly string Call = new OptionContract("AAPL", Expiry, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> PriceAsync(double vol) =>
        _factory.CreateClient().PostAsJsonAsync("/api/pricing", new { symbol = Call, vol });

    [Theory]
    [InlineData(25)]
    [InlineData(5.01)]
    [InlineData(-0.1)]
    public async Task VolOutsideTheSolversRangeIsRejected(double vol)
    {
        var response = await PriceAsync(vol);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var detail = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();
        Assert.Contains("vol must be between 0 and 5 (a fraction: 0.25 is 25%)", detail);
    }

    [Theory]
    [InlineData(0.25)]
    [InlineData(5.0)]
    [InlineData(0)]
    public async Task VolInsideTheRangeIsPriced(double vol)
    {
        var response = await PriceAsync(vol);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var priced = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(vol, priced.GetProperty("vol").GetDouble());
        Assert.True(priced.GetProperty("price").GetDouble() >= 0);
    }

    [Fact]
    public async Task SolvingFromAPriceIsUnaffected()
    {
        var client = _factory.CreateClient();
        var priced = await (await PriceAsync(0.3)).Content.ReadFromJsonAsync<JsonElement>();
        var solved = await (await client.PostAsJsonAsync("/api/pricing",
            new { symbol = Call, price = priced.GetProperty("price").GetDecimal() })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0.3, solved.GetProperty("vol").GetDouble(), 6);
    }
}
