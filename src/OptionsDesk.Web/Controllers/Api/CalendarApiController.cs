using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>A year's exchange holidays (full-day closures) and standard monthly expiries, each in date order.</summary>
public sealed record CalendarYear(int Year, IReadOnlyList<DateOnly> Holidays, IReadOnlyList<DateOnly> MonthlyExpiries);

[ApiController]
[Route("api/calendar")]
public class CalendarApiController : ControllerBase
{
    [HttpGet("{year:int}")]
    public ActionResult<CalendarYear> Get(int year)
    {
        try
        {
            var holidays = MarketCalendar.HolidaysIn(year).Order().ToList();
            var expiries = Enumerable.Range(1, 12).Select(m => MarketCalendar.MonthlyExpiry(year, m)).ToList();
            return new CalendarYear(year, holidays, expiries);
        }
        catch (ArgumentOutOfRangeException e)
        {
            // Before the holiday rules start, or past the last year a date can hold.
            return Problem(e.Message, statusCode: 400);
        }
    }
}
