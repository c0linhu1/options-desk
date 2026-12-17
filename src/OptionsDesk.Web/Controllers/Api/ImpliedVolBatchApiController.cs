using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

public sealed record PriceQuote(string Symbol, decimal Price);

public sealed record ImpliedVolBatchRequest(IReadOnlyList<PriceQuote> Quotes);

/// <param name="Vol">Implied vol as a fraction, or null when no vol reproduces the price.</param>
public sealed record ImpliedVolResult(string Symbol, decimal Price, double? Vol);

[ApiController]
[Route("api/pricing/implied-vols")]
public class ImpliedVolBatchApiController(MarketDataService market) : ControllerBase
{
    public const int MaxQuotes = 200;

    /// <summary>
    /// The implied vol of each price, in request order. A price no vol reproduces (outside the no-arbitrage range)
    /// gets a null vol rather than failing the batch; an unknown or unlisted symbol fails the whole request.
    /// </summary>
    [HttpPost]
    public ActionResult<IReadOnlyList<ImpliedVolResult>> Solve(ImpliedVolBatchRequest req)
    {
        if (req.Quotes.Count > MaxQuotes)
            return Problem($"at most {MaxQuotes} quotes per request", statusCode: 422);
        try
        {
            var results = new List<ImpliedVolResult>(req.Quotes.Count);
            foreach (var quote in req.Quotes)
            {
                var inst = market.Resolve(quote.Symbol);
                if (inst.Contract is not { } c)
                    return Problem($"{quote.Symbol} is not an option", statusCode: 422);
                var u = inst.Underlying;
                var vol = ImpliedVolatility.Solve(c.Right, (double)quote.Price, (double)u.Spot, (double)c.Strike,
                    market.TimeToExpiry(c.Expiry), market.Rate, u.DividendYield);
                results.Add(new ImpliedVolResult(c.Symbol, quote.Price, double.IsNaN(vol) ? null : vol));
            }
            return results;
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
        catch (Exception e) when (e is DeskException or PricingException or FormatException or ArgumentException)
        {
            return Problem(e.Message, statusCode: 422);
        }
    }
}
