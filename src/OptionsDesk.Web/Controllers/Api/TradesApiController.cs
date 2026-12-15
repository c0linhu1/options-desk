using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

[ApiController]
[Route("api/trades")]
[AutoValidateAntiforgeryToken]
public class TradesApiController(TradeBookingService booking, IOptions<DeskOptions> options,
    ILogger<TradesApiController> logger) : ControllerBase
{
    [HttpPost]
    public ActionResult<BookingResult> Book(TradeTicket ticket)
    {
        // TODO: take the trader from the signed-in user once the desk has authentication.
        var trader = options.Value.DefaultTrader;
        try
        {
            var result = Logged(ticket, trader, booking.Book(ticket, trader));
            return result.Booked ? StatusCode(201, result) : UnprocessableEntity(result);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return NotFound(Logged(ticket, trader, BookingResult.Rejected(ticket.Symbol, [e.Message])));
        }
        catch (Exception e) when (e is DeskException or FormatException or ArgumentException)
        {
            return UnprocessableEntity(Logged(ticket, trader, BookingResult.Rejected(ticket.Symbol, [e.Message])));
        }
    }

    private BookingResult Logged(TradeTicket ticket, string trader, BookingResult result)
    {
        if (result.Booked)
            logger.Booked(result.TradeId, trader, ticket.Side, ticket.Quantity, result.Symbol, ticket.Price,
                ticket.Account);
        else
            logger.Rejected(trader, ticket.Side, ticket.Quantity, result.Symbol, ticket.Price, ticket.Account,
                string.Join("; ", result.Problems));
        return result;
    }
}
