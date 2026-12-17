using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <param name="Vol">Vol as a fraction (0.25 is 25%). Defaults to the smile vol at the option's strike and expiry.</param>
public sealed record AmericanPricingRequest(string Symbol, double? Vol = null);

/// <summary>
/// Per-share values. <see cref="EarlyExercisePremium"/> is American minus European; for a call on a stock without
/// dividends it is zero up to the tree's discretization error (about a cent).
/// </summary>
public sealed record AmericanPricingResponse(string Symbol, double Vol, double TimeToExpiry, double European,
    double American, double EarlyExercisePremium, int Steps);

[ApiController]
[Route("api/pricing/american")]
public class AmericanPricingApiController(MarketDataService market) : ControllerBase
{
    public const int Steps = 400;

    /// <summary>The option's American value from the binomial tree next to its Black-Scholes value.</summary>
    [HttpPost]
    public ActionResult<AmericanPricingResponse> Price(AmericanPricingRequest req)
    {
        try
        {
            var inst = market.Resolve(req.Symbol);
            if (inst.Contract is not { } c)
                return Problem("pricing needs an option symbol", statusCode: 422);

            var u = inst.Underlying;
            var (spot, strike) = ((double)u.Spot, (double)c.Strike);
            var t = market.TimeToExpiry(c.Expiry);
            var vol = req.Vol ?? market.SmileVol(u, c.Strike, c.Expiry);
            var european = BlackScholes.Price(c.Right, spot, strike, t, vol, market.Rate, u.DividendYield);
            var american = BinomialTree.AmericanPrice(c.Right, spot, strike, t, vol, market.Rate, u.DividendYield, Steps);
            return new AmericanPricingResponse(c.Symbol, vol, t, european, american, american - european, Steps);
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
