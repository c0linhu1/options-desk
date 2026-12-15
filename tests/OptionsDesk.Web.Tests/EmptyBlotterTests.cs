using System.Net;
using System.Text.RegularExpressions;

namespace OptionsDesk.Web.Tests;

public class EmptyBlotterTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<string> Message(string url)
    {
        var html = await _factory.CreateClient().GetStringAsync(url);
        return Regex.Match(html, "<p[^>]*id=\"no-trades\">(.*?)</p>", RegexOptions.Singleline).Groups[1].Value;
    }

    [Theory]
    [InlineData("/Trades", "No trades.")]
    [InlineData("/Trades?trader=trader2", "No trades for trader <strong>trader2</strong>.")]
    [InlineData("/Trades?underlying=aapl", "No trades in <strong>AAPL</strong>.")]
    [InlineData("/Trades?underlying=AAPL&trader=trader2", "No trades for trader <strong>trader2</strong> in <strong>AAPL</strong>.")]
    [InlineData("/Trades?trader=%20%20", "No trades.")]
    public async Task EmptyBlotterNamesTheFilters(string url, string expected)
    {
        Assert.Equal(expected, await Message(url));
    }

    [Fact]
    public async Task FilterThatMatchesShowsTheTrades()
    {
        var client = await _factory.TradingClientAsync();
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("AAPL", "Buy", 100, 228.50m)).StatusCode);
        var html = await client.GetStringAsync("/Trades?underlying=AAPL&trader=trader1");
        Assert.DoesNotContain("id=\"no-trades\"", html);
        Assert.Contains("<td class=\"font-monospace\">AAPL</td>", html);
    }
}
