using System.Text.RegularExpressions;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class RiskDeltaWarningTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static string Row(string html, string underlying) =>
        Regex.Match(html, $"<tr[^>]*>\\s*<td>{underlying}</td>").Value;

    [Fact]
    public async Task UnderlyingAtEightyPercentIsHighlightedAndNamed()
    {
        // 80,000 AAPL shares is 80% of the 100,000-share limit; 5,000 KO is 5%.
        _factory.AddTrades(("AAPL", Side.Buy, 80_000, 228.50m), ("KO", Side.Buy, 5_000, 69.80m));

        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        var warning = Regex.Match(html, "<div[^>]*id=\"delta-limit-warning\">(.*?)</div>", RegexOptions.Singleline);
        Assert.True(warning.Success);
        Assert.Contains("<strong>AAPL</strong>", warning.Value);
        Assert.Contains("80% or more of 100,000 shares", warning.Value);
        Assert.Contains("table-warning", Row(html, "AAPL"));
        Assert.DoesNotContain("table-warning", Row(html, "KO"));
    }

    [Fact]
    public async Task SeveralUnderlyingsAreListedInOrder()
    {
        _factory.AddTrades(("XOM", Side.Buy, 90_000, 118.30m), ("JPM", Side.Buy, 85_000, 221.75m));
        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        Assert.Contains("<strong>JPM, XOM</strong>", html);
    }

    [Fact]
    public async Task NoWarningBelowTheThreshold()
    {
        _factory.AddTrades(("AAPL", Side.Buy, 79_000, 228.50m));
        var html = await _factory.CreateClient().GetStringAsync("/Risk");
        Assert.DoesNotContain("delta-limit-warning", html);
        Assert.DoesNotContain("table-warning", html);
    }
}
