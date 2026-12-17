using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class ExpirationDayTests : IDisposable
{
    private static readonly DateOnly Oct16 = new(2026, 10, 16);
    private static readonly DateOnly Nov20 = new(2026, 11, 20);
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public void TheNearestExpiryOnItsDay() => Assert.Equal(Oct16, ExpirationDay.Today([Oct16, Nov20], Oct16));

    [Theory]
    [InlineData("2026-10-14")]
    [InlineData("2026-10-15")]
    [InlineData("2026-10-17")]
    public void NotOnOtherDays(string today) => Assert.Null(ExpirationDay.Today([Oct16, Nov20], DateOnly.Parse(today)));

    [Fact]
    public void OnlyTheNearestCounts() => Assert.Null(ExpirationDay.Today([Oct16, Nov20], Nov20));

    [Fact]
    public void NoExpiries() => Assert.Null(ExpirationDay.Today([], Oct16));

    [Fact]
    public async Task NoReminderTwoDaysBefore()
    {
        // The test desk is valued Wednesday 2026-10-14; October's options expire Friday.
        var html = await _factory.CreateClient().GetStringAsync("/");
        Assert.DoesNotContain("expiration-day", html);
        Assert.Contains("AAPL", html);
    }
}
