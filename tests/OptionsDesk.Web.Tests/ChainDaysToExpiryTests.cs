using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class ChainDaysToExpiryTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static ChainViewModel Model(DateOnly asOf, DateOnly expiry) =>
        new(null!, [], [expiry], expiry, MarketCalendar.YearFraction(asOf, expiry), []);

    [Theory]
    [InlineData("2026-10-15", "2026-10-16", 1, "1 day")]
    [InlineData("2026-10-14", "2026-10-16", 2, "2 days")]
    [InlineData("2026-10-16", "2026-11-20", 35, "35 days")]
    [InlineData("2026-12-20", "2027-01-15", 26, "26 days")]
    public void CountsWholeDays(string asOf, string expiry, int days, string text)
    {
        var m = Model(DateOnly.Parse(asOf), DateOnly.Parse(expiry));
        Assert.Equal(days, m.DaysToExpiry);
        Assert.Equal(text, m.DaysToExpiryText);
    }

    [Theory]
    [InlineData("2026-10-16", "2 days")]
    [InlineData("2026-11-20", "37 days")]
    [InlineData("2027-01-15", "93 days")]
    public async Task HeadingShowsTheDays(string expiry, string text)
    {
        var html = await _factory.CreateClient().GetStringAsync($"/Chain/AAPL?expiry={expiry}");
        Assert.Contains($"<span id=\"days-to-expiry\">{text}</span>", html);
    }
}
