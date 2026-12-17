using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>A booked trade as stored. Quantity is shares for stock and contracts for options.</summary>
public sealed record TradeResponse(int Id, string Symbol, string Underlying, Side Side, int Quantity, decimal Price,
    int Multiplier, decimal Notional, string Trader, string Account, DateOnly TradeDate, DateOnly SettleDate,
    DateTimeOffset BookedAt);

[ApiController]
[Route("api/trades")]
[AutoValidateAntiforgeryToken]
public class TradesApiController(TradeBookingService booking, DeskDbContext db, IOptions<DeskOptions> options)
    : ControllerBase
{
    [HttpPost]
    public ActionResult<BookingResult> Book(TradeTicket ticket)
    {
        try
        {
            // TODO: take the trader from the signed-in user once the desk has authentication.
            var result = booking.Book(ticket, options.Value.DefaultTrader);
            return result.Booked
                ? CreatedAtAction(nameof(Get), new { id = result.TradeId }, result)
                : UnprocessableEntity(result);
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

    /// <summary>One booked trade. A read, so the antiforgery check (unsafe methods only) doesn't apply.</summary>
    [HttpGet("{id:int}")]
    public ActionResult<TradeResponse> Get(int id)
    {
        var t = db.Trades.AsNoTracking().SingleOrDefault(t => t.Id == id);
        if (t is null)
            return Problem($"no trade {id}", statusCode: 404);
        return new TradeResponse(t.Id, t.Symbol, t.Underlying, t.Side, t.Quantity, t.Price, t.Multiplier,
            t.Quantity * t.Price * t.Multiplier, t.Trader, t.Account, t.TradeDate, t.SettleDate, t.BookedAt);
    }
}
