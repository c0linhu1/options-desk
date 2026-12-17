using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <param name="Vol">Implied vol as a fraction (0.25 is 25%).</param>
public sealed record SurfacePoint(decimal Strike, double Vol);

/// <param name="Days">Calendar days from the valuation date.</param>
/// <param name="TimeToExpiry">Years, ACT/365.</param>
public sealed record SurfaceSlice(DateOnly Expiry, int Days, double TimeToExpiry, IReadOnlyList<SurfacePoint> Points);

public sealed record VolSurface(string Symbol, decimal Spot, IReadOnlyList<SurfaceSlice> Expiries);

[ApiController]
[Route("api/surface")]
public class VolSurfaceApiController(MarketDataService market) : ControllerBase
{
    /// <summary>
    /// The smile vol at each listed strike for each listed expiry, nearest expiry first and strikes ascending: the vols
    /// the chain quotes (calls and puts at a strike share one vol).
    /// </summary>
    [HttpGet("{symbol}")]
    public ActionResult<VolSurface> Get(string symbol)
    {
        try
        {
            var u = market.GetUnderlying(symbol);
            var strikes = market.Strikes(u.Spot);
            var slices = market.ListedExpiries()
                .Select(e => new SurfaceSlice(e, e.DayNumber - market.Today.DayNumber, market.TimeToExpiry(e),
                    strikes.Select(k => new SurfacePoint(k, market.SmileVol(u, k, e))).ToList()))
                .ToList();
            return new VolSurface(u.Symbol, u.Spot, slices);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
    }
}
