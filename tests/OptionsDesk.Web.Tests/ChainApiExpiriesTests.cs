using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace OptionsDesk.Web.Tests;

public class ChainApiExpiriesTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static List<string> Expiries(JsonElement chain) =>
        chain.GetProperty("expiries").EnumerateArray().Select(e => e.GetString()!).ToList();

    [Fact]
    public async Task ListsTheFourListedExpiriesAndTheFrontMonthsDays()
    {
        // Valued Wednesday 2026-10-14: the October expiry is Friday the 16th.
        var chain = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/chain/AAPL");
        Assert.Equal(["2026-10-16", "2026-11-20", "2026-12-18", "2027-01-15"], Expiries(chain));
        Assert.Equal("2026-10-16", chain.GetProperty("expiry").GetString());
        Assert.Equal(2, chain.GetProperty("daysToExpiry").GetInt32());
    }

    [Theory]
    [InlineData("2026-11-20", 37)]
    [InlineData("2027-01-15", 93)] // across the year end
    public async Task DaysToALaterExpiry(string expiry, int days)
    {
        var chain = await _factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/chain/KO?expiry={expiry}");
        Assert.Equal(expiry, chain.GetProperty("expiry").GetString());
        Assert.Equal(days, chain.GetProperty("daysToExpiry").GetInt32());
    }

    [Fact]
    public async Task FollowsTheConfiguredNumberOfExpiries()
    {
        using var two = _factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration(c =>
            c.AddInMemoryCollection(new Dictionary<string, string?> { ["Desk:ExpiriesListed"] = "2" })));
        var chain = await two.CreateClient().GetFromJsonAsync<JsonElement>("/api/chain/AAPL");
        Assert.Equal(["2026-10-16", "2026-11-20"], Expiries(chain));
    }

    [Fact]
    public async Task EveryListedExpiryCanBeRequested()
    {
        var client = _factory.CreateClient();
        var chain = await client.GetFromJsonAsync<JsonElement>("/api/chain/SPY");
        foreach (var expiry in Expiries(chain))
            (await client.GetAsync($"/api/chain/SPY?expiry={expiry}")).EnsureSuccessStatusCode();
    }
}
