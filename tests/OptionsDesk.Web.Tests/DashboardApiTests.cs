using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class DashboardApiTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task EveryValueTheApiReturnsHasAMatchingCellOnTheDashboard()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/");
        var rows = await client.GetFromJsonAsync<JsonElement>("/api/dashboard");

        Assert.Contains("data-dashboard", html);
        Assert.Equal(8, rows.GetArrayLength());
        foreach (var row in rows.EnumerateArray())
        {
            var symbol = row.GetProperty("symbol").GetString()!;
            Assert.Equal(Fmt.Price(row.GetProperty("spot").GetDecimal()), Cell(html, symbol, "spot"));
            Assert.Equal(Fmt.Pct(row.GetProperty("atmVol").GetDouble()), Cell(html, symbol, "vol"));
        }
        Assert.Equal(16, Regex.Matches(html, "data-live=").Count);
    }

    [Fact]
    public async Task CompiledRefreshScriptIsServed()
    {
        var response = await _factory.CreateClient().GetAsync("/js/dashboard.js");
        response.EnsureSuccessStatusCode();
        Assert.Contains("data-dashboard", await response.Content.ReadAsStringAsync());
    }

    private static string Cell(string html, string symbol, string field)
    {
        var m = Regex.Match(html, $"data-live=\"{Regex.Escape(symbol)}[|]{field}\"[^>]*>([^<]*)<");
        Assert.True(m.Success, $"no {field} cell for {symbol}");
        return m.Groups[1].Value;
    }
}
