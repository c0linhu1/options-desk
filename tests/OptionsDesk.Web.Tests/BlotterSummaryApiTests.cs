using System.Net.Http.Json;
using System.Text.Json;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class BlotterSummaryApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string Call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<List<JsonElement>> GetAsync(string query = "") =>
        (await _factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/blotter/summary{query}")).EnumerateArray().ToList();

    [Fact]
    public async Task EmptyBlotter() => Assert.Empty(await GetAsync());

    [Fact]
    public async Task TotalsEachSymbolBySide()
    {
        _factory.AddTrades(
            ("AAPL", Side.Buy, 100, 228.50m),
            ("AAPL", Side.Sell, 40, 230.00m),
            (Call, Side.Buy, 5, 4.00m),
            (Call, Side.Sell, 8, 4.50m),
            ("KO", Side.Sell, 300, 70.00m));

        var rows = await GetAsync();
        Assert.Equal(["AAPL", Call, "KO"], rows.Select(r => r.GetProperty("symbol").GetString()));

        var aapl = rows[0];
        Assert.Equal((2, 100, 40, 60), (aapl.GetProperty("trades").GetInt32(), aapl.GetProperty("bought").GetInt32(),
            aapl.GetProperty("sold").GetInt32(), aapl.GetProperty("netQuantity").GetInt32()));
        Assert.Equal((22_850m, 9_200m, -13_650m), (aapl.GetProperty("boughtNotional").GetDecimal(),
            aapl.GetProperty("soldNotional").GetDecimal(), aapl.GetProperty("netCash").GetDecimal()));

        var call = rows[1]; // contracts, and notionals per 100 shares
        Assert.Equal(("AAPL", -3), (call.GetProperty("underlying").GetString(), call.GetProperty("netQuantity").GetInt32()));
        Assert.Equal((2_000m, 3_600m, 1_600m), (call.GetProperty("boughtNotional").GetDecimal(),
            call.GetProperty("soldNotional").GetDecimal(), call.GetProperty("netCash").GetDecimal()));

        var ko = rows[2];
        Assert.Equal((0, 300, -300, 21_000m), (ko.GetProperty("bought").GetInt32(), ko.GetProperty("sold").GetInt32(),
            ko.GetProperty("netQuantity").GetInt32(), ko.GetProperty("netCash").GetDecimal()));
    }

    [Theory]
    [InlineData("?underlying=AAPL")]
    [InlineData("?underlying=aapl")]
    [InlineData("?underlying=%20AAPL")]
    public async Task FiltersByUnderlying(string query)
    {
        _factory.AddTrades(("AAPL", Side.Buy, 100, 228.50m), (Call, Side.Buy, 5, 4.00m), ("KO", Side.Sell, 300, 70.00m));
        var rows = await GetAsync(query);
        Assert.Equal(["AAPL", Call], rows.Select(r => r.GetProperty("symbol").GetString()));
    }

    [Fact]
    public async Task EmptyFilterMeansEverything()
    {
        _factory.AddTrades(("AAPL", Side.Buy, 100, 228.50m), ("KO", Side.Sell, 300, 70.00m));
        Assert.Equal(2, (await GetAsync("?underlying=")).Count);
    }
}
