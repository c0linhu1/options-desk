using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class ExpiryTabTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task EachExpiryTabShowsItsDaysToExpiry()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Chain/AAPL");
        var today = DateOnly.FromDateTime(DateTime.Today);
        foreach (var expiry in MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 4))
            Assert.Contains($"{expiry:MMM dd} <small class=\"text-muted\">{expiry.DayNumber - today.DayNumber}d</small>", html);
    }
}
