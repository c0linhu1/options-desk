using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OptionsDesk.Web.Tests;

public class ExpiryCalendarApiTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task MonthlyExpiriesNearestFirstWithDays()
    {
        var cal = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/expiries/spy");
        Assert.Equal("SPY", cal.GetProperty("underlying").GetString());
        Assert.Equal("2026-10-14", cal.GetProperty("asOf").GetString());
        var entries = cal.GetProperty("expiries").EnumerateArray().ToList();
        Assert.Equal(6, entries.Count);
        Assert.Equal(["2026-10-16", "2026-11-20", "2026-12-18"], entries.Take(3).Select(e => e.GetProperty("expiry").GetString()));
        Assert.Equal([2, 37, 65], entries.Take(3).Select(e => e.GetProperty("days").GetInt32()));
        var days = entries.Select(e => e.GetProperty("days").GetInt32()).ToList();
        Assert.Equal(days.Order(), days);
    }

    [Fact]
    public async Task LinksPointAtTheUnderlyingsChain()
    {
        var client = _factory.CreateClient();
        var cal = await client.GetFromJsonAsync<JsonElement>("/api/expiries/KO");
        var front = cal.GetProperty("expiries")[0];
        Assert.Equal("/Chain/KO?expiry=2026-10-16", front.GetProperty("chainUrl").GetString());
        var page = await client.GetStringAsync(front.GetProperty("chainUrl").GetString());
        Assert.Contains("data-chain=\"KO\" data-expiry=\"2026-10-16\"", page);
    }

    [Fact]
    public async Task UnknownUnderlyingIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/api/expiries/NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
