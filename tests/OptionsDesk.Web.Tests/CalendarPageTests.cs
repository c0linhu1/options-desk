using System.Text.RegularExpressions;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class CalendarPageTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public void JuneteenthMovesTheJuneExpiry()
    {
        var asOf = new DateOnly(2026, 5, 20);
        var model = CalendarViewModel.Build(asOf, MarketCalendar.NextMonthlyExpiries(asOf, 2));

        var june = model.Expiries[0];
        Assert.Equal((new DateOnly(2026, 6, 18), new DateOnly(2026, 6, 19), 29, true),
            (june.Date, june.ThirdFriday, june.DaysAway, june.Moved));
        Assert.False(model.Expiries[1].Moved);
        // Memorial Day, Juneteenth, and Independence Day observed on Friday July 3; nothing after the July 17 expiry.
        Assert.Equal([new DateOnly(2026, 5, 25), new DateOnly(2026, 6, 19), new DateOnly(2026, 7, 3)], model.Holidays);
    }

    [Fact]
    public void HolidaysRunAcrossTheYearEnd()
    {
        var asOf = new DateOnly(2026, 12, 25);
        var model = CalendarViewModel.Build(asOf, [new DateOnly(2027, 1, 15)]);
        Assert.Equal([new DateOnly(2026, 12, 25), new DateOnly(2027, 1, 1)], model.Holidays);
    }

    [Fact]
    public async Task PageListsTheListedExpiriesAndHolidays()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Calendar");

        var expiries = Rows(html, "calendar-expiries");
        Assert.Equal(["2026-10-16", "2026-11-20", "2026-12-18", "2027-01-15"], expiries.Select(r => r[0]));
        Assert.Equal(["Friday", "2", ""], expiries[0][1..]);
        Assert.Equal(["2026-11-26", "2026-12-25", "2027-01-01"], Rows(html, "calendar-holidays").Select(r => r[0]));
        Assert.Contains("href=\"/Calendar\"", html);
    }

    private static List<string[]> Rows(string html, string id)
    {
        var table = Regex.Match(html, $"<table[^>]*id=\"{id}\".*?<tbody>(.*?)</tbody>", RegexOptions.Singleline);
        Assert.True(table.Success, $"no {id} table");
        return Regex.Matches(table.Groups[1].Value, "<tr>(.*?)</tr>", RegexOptions.Singleline)
            .Select(r => Regex.Matches(r.Groups[1].Value, "<td[^>]*>(.*?)</td>", RegexOptions.Singleline)
                .Select(c => Regex.Replace(c.Groups[1].Value, @"\s+", " ").Trim()).ToArray())
            .ToList();
    }
}
