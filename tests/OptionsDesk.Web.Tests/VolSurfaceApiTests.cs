using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class VolSurfaceApiTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task EveryListedExpiryAndStrike()
    {
        var surface = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/surface/aapl");
        Assert.Equal("AAPL", surface.GetProperty("symbol").GetString());
        var slices = surface.GetProperty("expiries").EnumerateArray().ToList();
        Assert.Equal(["2026-10-16", "2026-11-20", "2026-12-18", "2027-01-15"], slices.Select(s => s.GetProperty("expiry").GetString()));
        Assert.Equal([2, 37, 65, 93], slices.Select(s => s.GetProperty("days").GetInt32()));
        foreach (var slice in slices)
        {
            var strikes = slice.GetProperty("points").EnumerateArray().Select(p => p.GetProperty("strike").GetDecimal()).ToList();
            Assert.Equal(17, strikes.Count);
            Assert.Equal(strikes.Order(), strikes);
            Assert.All(slice.GetProperty("points").EnumerateArray(), p => Assert.True(p.GetProperty("vol").GetDouble() >= VolSmile.MinVol));
        }
    }

    [Theory]
    [InlineData("MSFT", 1)]
    [InlineData("KO", 3)]
    public async Task VolsAreTheChainsVols(string symbol, int expiryIndex)
    {
        var client = _factory.CreateClient();
        var surface = await client.GetFromJsonAsync<JsonElement>($"/api/surface/{symbol}");
        var slice = surface.GetProperty("expiries")[expiryIndex];
        var chain = await client.GetFromJsonAsync<JsonElement>($"/api/chain/{symbol}?expiry={slice.GetProperty("expiry").GetString()}");

        var rows = chain.GetProperty("rows").EnumerateArray().ToList();
        var points = slice.GetProperty("points").EnumerateArray().ToList();
        Assert.Equal(rows.Count, points.Count);
        foreach (var (row, point) in rows.Zip(points))
        {
            Assert.Equal(row.GetProperty("strike").GetDecimal(), point.GetProperty("strike").GetDecimal());
            Assert.Equal(row.GetProperty("call").GetProperty("vol").GetDouble(), point.GetProperty("vol").GetDouble(), 12);
            Assert.Equal(row.GetProperty("put").GetProperty("vol").GetDouble(), point.GetProperty("vol").GetDouble(), 12);
        }
    }

    [Fact]
    public async Task UnknownUnderlyingIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/api/surface/NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
