using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OptionsDesk.Data;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

[ApiController]
[Route("api/trades")]
[AutoValidateAntiforgeryToken]
public class TradesApiController(TradeBookingService booking, IOptions<DeskOptions> options) : ControllerBase
{
    /// <summary>The blotter, newest first, with the Trades page's filters. Both dates are inclusive.</summary>
    [HttpGet]
    public ActionResult<IReadOnlyList<TradeRow>> Query([FromServices] DeskDbContext db, string? underlying = null,
        string? trader = null, DateOnly? from = null, DateOnly? to = null)
    {
        if (from > to)
            return Problem($"from {from:yyyy-MM-dd} is after to {to:yyyy-MM-dd}", statusCode: 400);
        var query = db.Trades.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(underlying))
            query = query.Where(t => t.Underlying == underlying.ToUpper());
        if (!string.IsNullOrWhiteSpace(trader))
            query = query.Where(t => t.Trader == trader);
        if (from is { } first)
            query = query.Where(t => t.TradeDate >= first);
        if (to is { } last)
            query = query.Where(t => t.TradeDate <= last);
        return query.OrderByDescending(t => t.Id).AsEnumerable().Select(TradeRow.From).ToList();
    }

    [HttpPost]
    public ActionResult<BookingResult> Book(TradeTicket ticket)
    {
        try
        {
            // TODO: take the trader from the signed-in user once the desk has authentication.
            var result = booking.Book(ticket, options.Value.DefaultTrader);
            return result.Booked ? StatusCode(201, result) : UnprocessableEntity(result);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return NotFound(BookingResult.Rejected(ticket.Symbol, [e.Message]));
        }
        catch (Exception e) when (e is DeskException or FormatException or ArgumentException)
        {
            return UnprocessableEntity(BookingResult.Rejected(ticket.Symbol, [e.Message]));
        }
    }
}
