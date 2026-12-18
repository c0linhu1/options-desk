using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

public sealed record ChainQuote(string Symbol, decimal Bid, decimal Ask, double Vol, double Delta, double Vega);

public sealed record ChainQuoteRow(decimal Strike, ChainQuote Call, ChainQuote Put);

/// <param name="DaysToExpiry">Calendar days from the valuation date to <paramref name="Expiry"/>.</param>
/// <param name="Expiries">Every listed expiry, nearest first; any of them can be asked for with <c>?expiry=</c>.</param>
public sealed record ChainResponse(string Symbol, decimal Spot, DateOnly Expiry, int DaysToExpiry,
    IReadOnlyList<DateOnly> Expiries, IReadOnlyList<ChainQuoteRow> Rows);

[ApiController]
[Route("api/chain")]
public class ChainApiController(MarketDataService market) : ControllerBase
{
    /// <summary>One expiry of the chain (default: the front month), for refreshing the chain page in place.</summary>
    [HttpGet("{symbol}")]
    public ActionResult<ChainResponse> Get(string symbol, DateOnly? expiry = null)
    {
        try
        {
            var u = market.GetUnderlying(symbol);
            var expiries = market.ListedExpiries();
            var selected = expiry ?? expiries[0];
            var rows = market.Chain(u, selected)
                .Select(r => new ChainQuoteRow(r.Strike, Quote(r.Call), Quote(r.Put)))
                .ToList();
            return new ChainResponse(u.Symbol, u.Spot, selected, selected.DayNumber - market.Today.DayNumber, expiries,
                rows);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
        catch (DeskException e)
        {
            return Problem(e.Message, statusCode: 400);
        }
    }

    private static ChainQuote Quote(OptionQuote q) => new(q.Contract.Symbol, q.Bid, q.Ask, q.Vol, q.Delta, q.Vega);
}
