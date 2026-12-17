using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class LimitsApiTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<JsonElement> CollarAsync(string mid) =>
        _factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/limits/collar?mid={mid}");

    [Fact]
    public async Task ListsTheConfiguredLimits()
    {
        var r = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/limits");
        var limits = r.GetProperty("limits");
        Assert.Equal(500, limits.GetProperty("maxOrderContracts").GetInt32());
        Assert.Equal(50_000, limits.GetProperty("maxOrderShares").GetInt32());
        Assert.Equal(5_000_000m, limits.GetProperty("maxOrderNotional").GetDecimal());
        Assert.Equal(100_000, limits.GetProperty("maxUnderlyingDelta").GetDouble());
        Assert.Equal(50_000, limits.GetProperty("maxPortfolioVega").GetDouble());
        Assert.Equal(10m, limits.GetProperty("priceCollarPercent").GetDecimal());
        Assert.Equal("10% of the mid, at least $0.10", r.GetProperty("summary").GetString());
    }

    [Theory]
    [InlineData("5.00", 0.50, 4.50, 5.50)] // 10% of the mid
    [InlineData("228.50", 22.85, 205.65, 251.35)]
    [InlineData("0.50", 0.10, 0.40, 0.60)] // the $0.10 floor
    [InlineData("0.05", 0.10, 0, 0.15)] // never below zero
    public async Task CollarAroundAMid(string mid, decimal collar, decimal low, decimal high)
    {
        var r = await CollarAsync(mid);
        Assert.Equal((collar, low, high),
            (r.GetProperty("collar").GetDecimal(), r.GetProperty("low").GetDecimal(), r.GetProperty("high").GetDecimal()));
    }

    [Theory]
    [InlineData(5.00)]
    [InlineData(0.50)]
    [InlineData(31.20)]
    public async Task EdgesAreWhatPreTradeRiskAccepts(double midValue)
    {
        var mid = (decimal)midValue;
        var r = await CollarAsync(mid.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var high = r.GetProperty("high").GetDecimal();
        var ctx = new RiskContext(mid, 0.5, 0.1, 0, 0, IsOption: true);
        Order At(decimal price) => new("AAPL  261120C00230000", Side.Buy, 1, price, "t", "a", DeskFactory.AsOf, 100);

        Assert.Empty(PreTradeRisk.Check(At(high), ctx, new RiskLimits()));
        Assert.Contains(PreTradeRisk.Check(At(high + 0.01m), ctx, new RiskLimits()), p => p.Contains("from the mid"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public async Task MidMustBePositive(string mid)
    {
        var response = await _factory.CreateClient().GetAsync($"/api/limits/collar?mid={mid}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
