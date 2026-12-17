using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <param name="Days">Calendar days from the valuation date.</param>
/// <param name="TimeToExpiry">Years, ACT/365, as the chain prices with.</param>
/// <param name="Forward">Spot carried to expiry at the desk rate less the dividend yield: S e^((r - q) t).</param>
public sealed record ForwardPoint(DateOnly Expiry, int Days, double TimeToExpiry, double Forward);

/// <param name="Rate">The desk's risk-free rate, as a fraction (0.04 is 4%).</param>
/// <param name="DividendYield">The underlying's continuous dividend yield, as a fraction.</param>
public sealed record ForwardCurve(string Symbol, decimal Spot, double Rate, double DividendYield,
    IReadOnlyList<ForwardPoint> Forwards);

[ApiController]
[Route("api/forwards")]
public class ForwardsApiController(MarketDataService market) : ControllerBase
{
    /// <summary>The underlying's forward for each listed expiry, nearest first: the forward the chain is priced off.</summary>
    [HttpGet("{symbol}")]
    public ActionResult<ForwardCurve> Get(string symbol)
    {
        try
        {
            var u = market.GetUnderlying(symbol);
            var spot = (double)u.Spot;
            var points = market.ListedExpiries()
                .Select(expiry =>
                {
                    var t = market.TimeToExpiry(expiry);
                    var forward = spot * Math.Exp((market.Rate - u.DividendYield) * t);
                    return new ForwardPoint(expiry, expiry.DayNumber - market.Today.DayNumber, t, forward);
                })
                .ToList();
            return new ForwardCurve(u.Symbol, u.Spot, market.Rate, u.DividendYield, points);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
    }
}
