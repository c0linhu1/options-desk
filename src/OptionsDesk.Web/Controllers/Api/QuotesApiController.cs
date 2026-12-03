using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

public sealed record InstrumentMarket(string Symbol, decimal Bid, decimal Ask, decimal Mid);

[ApiController]
[Route("api/quotes")]
public class QuotesApiController(MarketDataService market) : ControllerBase
{
    /// <summary>Bid, ask and mid for a stock ticker or an OCC option symbol. A stock trades at its spot.</summary>
    [HttpGet("{symbol}")]
    public ActionResult<InstrumentMarket> Get(string symbol)
    {
        try
        {
            var inst = market.Resolve(symbol);
            if (inst.Contract is not { } contract)
                return new InstrumentMarket(inst.Symbol, inst.Mid, inst.Mid, inst.Mid);
            var q = market.Quote(inst.Underlying, contract);
            return new InstrumentMarket(contract.Symbol, q.Bid, q.Ask, q.Mid);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
        catch (Exception e) when (e is DeskException or FormatException or ArgumentException or PricingException)
        {
            return Problem(e.Message, statusCode: 422);
        }
    }
}
