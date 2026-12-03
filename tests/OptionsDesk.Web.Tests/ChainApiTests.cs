using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class ChainApiTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task ReturnsTheFrontMonthByDefault()
    {
        var chain = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/chain/AAPL");
        Assert.Equal("AAPL", chain.GetProperty("symbol").GetString());
        Assert.Equal(Front.ToString("yyyy-MM-dd"), chain.GetProperty("expiry").GetString());
        var strikes = chain.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("strike").GetDecimal()).ToList();
        Assert.NotEmpty(strikes);
        Assert.Equal(strikes.Order(), strikes);
    }

    [Fact]
    public async Task UnknownUnderlyingIs404AndUnlistedExpiryIs400()
    {
        var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/chain/NOPE")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/chain/AAPL?expiry=2026-10-15")).StatusCode);
    }

    [Fact]
    public async Task EveryValueTheApiReturnsHasAMatchingCellOnThePage()
    {
        var client = _factory.CreateClient();
        var expiry = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 2)[1].ToString("yyyy-MM-dd");
        var html = await client.GetStringAsync($"/Chain/MSFT?expiry={expiry}");
        var chain = await client.GetFromJsonAsync<JsonElement>($"/api/chain/MSFT?expiry={expiry}");

        Assert.Contains($"data-chain=\"MSFT\" data-expiry=\"{expiry}\"", html);
        var cells = 0;
        foreach (var row in chain.GetProperty("rows").EnumerateArray())
        {
            foreach (var side in new[] { "call", "put" })
            {
                var q = row.GetProperty(side);
                var symbol = q.GetProperty("symbol").GetString()!;
                Assert.Equal(Fmt.Greek(q.GetProperty("delta").GetDouble()), Cell(html, symbol, "delta"));
                Assert.Equal(Fmt.Greek(q.GetProperty("vega").GetDouble()), Cell(html, symbol, "vega"));
                Assert.Equal(Fmt.Pct(q.GetProperty("vol").GetDouble()), Cell(html, symbol, "vol"));
                Assert.Equal(Fmt.Price(q.GetProperty("bid").GetDecimal()), Cell(html, symbol, "bid"));
                Assert.Equal(Fmt.Price(q.GetProperty("ask").GetDecimal()), Cell(html, symbol, "ask"));
                cells += 5;
            }
        }
        Assert.Equal(cells, Regex.Matches(html, "data-live=").Count);
    }

    [Fact]
    public async Task CompiledRefreshScriptIsServed()
    {
        var response = await _factory.CreateClient().GetAsync("/js/chain.js");
        response.EnsureSuccessStatusCode();
        Assert.Contains("data-live", await response.Content.ReadAsStringAsync());
    }

    private static string Cell(string html, string symbol, string field)
    {
        var m = Regex.Match(html, $"data-live=\"{Regex.Escape(symbol)}[|]{field}\"[^>]*>([^<]*)<");
        Assert.True(m.Success, $"no {field} cell for {symbol}");
        return m.Groups[1].Value;
    }
}
