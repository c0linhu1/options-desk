using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <param name="Days">Calendar days from the valuation date.</param>
/// <param name="ChainUrl">The underlying's chain page at this expiry.</param>
public sealed record ExpiryEntry(DateOnly Expiry, int Days, string ChainUrl);

public sealed record ExpiryCalendar(string Underlying, DateOnly AsOf, IReadOnlyList<ExpiryEntry> Expiries);

[ApiController]
[Route("api/expiries")]
public class ExpiriesApiController(MarketDataService market) : ControllerBase
{
    /// <summary>Monthly expiries listed for trading, six months out.</summary>
    public const int Months = 6;

    /// <summary>The upcoming monthly expiries, nearest first, for an expiry picker.</summary>
    [HttpGet("{underlying}")]
    public ActionResult<ExpiryCalendar> Get(string underlying)
    {
        try
        {
            var u = market.GetUnderlying(underlying);
            var today = market.Today;
            var entries = MarketCalendar.NextMonthlyExpiries(today, Months)
                .Select(e => new ExpiryEntry(e, e.DayNumber - today.DayNumber,
                    $"/Chain/{u.Symbol}?expiry={e.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"))
                .ToList();
            return new ExpiryCalendar(u.Symbol, today, entries);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
    }
}
