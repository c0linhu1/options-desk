using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Models;

/// <summary>A listed expiry, and the third Friday it would fall on if that weren't a holiday.</summary>
public sealed record CalendarExpiry(DateOnly Date, DateOnly ThirdFriday, int DaysAway)
{
    public bool Moved => Date != ThirdFriday;
}

/// <summary>The listed expiries and the exchange holidays from the valuation date through the last expiry.</summary>
public sealed record CalendarViewModel(DateOnly AsOf, IReadOnlyList<CalendarExpiry> Expiries,
    IReadOnlyList<DateOnly> Holidays)
{
    public static CalendarViewModel Build(DateOnly asOf, IReadOnlyList<DateOnly> expiries)
    {
        var rows = expiries
            .Select(e => new CalendarExpiry(e, MarketCalendar.ThirdFriday(e.Year, e.Month),
                e.DayNumber - asOf.DayNumber))
            .ToList();
        var last = expiries.Count > 0 ? expiries.Max() : asOf;
        var holidays = Enumerable.Range(asOf.Year, last.Year - asOf.Year + 1)
            .SelectMany(MarketCalendar.HolidaysIn)
            .Where(d => d >= asOf && d <= last)
            .Order()
            .ToList();
        return new CalendarViewModel(asOf, rows, holidays);
    }
}
