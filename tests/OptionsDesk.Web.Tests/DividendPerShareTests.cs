using System.Globalization;
using System.Text.RegularExpressions;
using OptionsDesk.Data;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class DividendPerShareTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static Underlying U(decimal spot, double yield) =>
        new() { Symbol = "X", Name = "X", Sector = "X", Spot = spot, DividendYield = yield };

    [Fact]
    public void NonPayerIsZero() => Assert.Equal(0m, Dividends.AnnualPerShare(U(251.20m, 0)));

    [Fact]
    public void RoundsToTheCent()
    {
        var d = Dividends.AnnualPerShare(U(123.45m, 0.0123));
        Assert.Equal(d, Math.Round(d, 2));
    }

    [Fact]
    public void ScalesWithSpot() =>
        Assert.Equal(2 * Dividends.AnnualPerShare(U(100m, 0.02)), Dividends.AnnualPerShare(U(200m, 0.02)));

    [Fact]
    public async Task DashboardShowsAColumnForEveryUnderlying()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        Assert.Contains("Div / share</th>", html);
        var rows = Regex.Matches(html, @"<tr>\s*<td><strong>(\w+)</strong>.*?</tr>", RegexOptions.Singleline);
        Assert.Equal(8, rows.Count);
        foreach (Match row in rows)
        {
            var cells = Regex.Matches(row.Value, "<td class=\"num\"[^>]*>([^<]*)</td>").Select(m => m.Groups[1].Value).ToList();
            Assert.Equal(4, cells.Count); // spot, ATM vol, yield, dividend per share
            var perShare = decimal.Parse(cells[3], CultureInfo.InvariantCulture);
            Assert.True(perShare >= 0, row.Groups[1].Value);
            if (row.Groups[1].Value == "TSLA")
                Assert.Equal("0.00", cells[3]);
        }
    }
}
