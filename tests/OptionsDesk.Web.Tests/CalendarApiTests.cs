using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class CalendarApiTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static List<string> Dates(JsonElement body, string name) =>
        body.GetProperty(name).EnumerateArray().Select(d => d.GetString()!).ToList();

    [Fact]
    public async Task ReturnsTheYearsHolidaysAndExpiries()
    {
        var body = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/calendar/2026");
        Assert.Equal(2026, body.GetProperty("year").GetInt32());
        Assert.Equal(
            ["2026-01-01", "2026-01-19", "2026-02-16", "2026-04-03", "2026-05-25", "2026-06-19", "2026-07-03",
                "2026-09-07", "2026-11-26", "2026-12-25"],
            Dates(body, "holidays"));
        Assert.Equal(
            ["2026-01-16", "2026-02-20", "2026-03-20", "2026-04-17", "2026-05-15", "2026-06-18", "2026-07-17",
                "2026-08-21", "2026-09-18", "2026-10-16", "2026-11-20", "2026-12-18"],
            Dates(body, "monthlyExpiries"));
    }

    [Fact]
    public async Task JuneteenthMovesJunesExpiryToThursday()
    {
        var body = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/calendar/2026");
        var june = DateOnly.Parse(Dates(body, "monthlyExpiries")[5]);
        Assert.Equal(DayOfWeek.Thursday, june.DayOfWeek);
        Assert.Equal(MarketCalendar.ThirdFriday(2026, 6).AddDays(-1), june);
    }

    [Theory]
    [InlineData(MarketCalendar.FirstSupportedYear - 1)]
    [InlineData(10000)]
    public async Task YearsOutsideTheCalendarAre400(int year)
    {
        var response = await _factory.CreateClient().GetAsync($"/api/calendar/{year}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("detail").GetString()));
    }
}
