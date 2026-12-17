namespace OptionsDesk.Web.Models;

public static class ExpirationDay
{
    /// <summary>
    /// The expiry that expires today, if any: the nearest of <paramref name="expiries"/> when it falls on
    /// <paramref name="today"/>.
    /// </summary>
    public static DateOnly? Today(IReadOnlyList<DateOnly> expiries, DateOnly today) =>
        expiries.Count > 0 && expiries[0] == today ? expiries[0] : null;
}
