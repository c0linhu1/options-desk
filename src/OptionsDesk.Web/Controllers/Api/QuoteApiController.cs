using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>
/// An instrument's mid and per-share Greeks (vega per vol point, theta per calendar day). A stock has delta 1
/// and no other Greeks.
/// </summary>
public sealed record InstrumentQuoteResponse(string Symbol, string Underlying, bool IsOption, int Multiplier,
    decimal Mid, double Delta, double Gamma, double Vega, double Theta);

[ApiController]
[Route("api/quote")]
public class QuoteApiController(MarketDataService market) : ControllerBase
{
    /// <summary>A stock ticker or an OCC option symbol, resolved as the ticket and booking do.</summary>
    [HttpGet("{symbol}")]
    public ActionResult<InstrumentQuoteResponse> Get(string symbol)
    {
        try
        {
            var q = market.Resolve(symbol);
            return new InstrumentQuoteResponse(q.Symbol, q.Underlying.Symbol, q.IsOption, q.Multiplier, q.Mid,
                q.Delta, q.Gamma, q.Vega, q.Theta);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
        catch (Exception e) when (e is DeskException or FormatException or ArgumentException)
        {
            return Problem(e.Message, statusCode: 400);
        }
    }
}
