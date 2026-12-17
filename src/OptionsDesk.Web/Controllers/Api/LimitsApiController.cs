using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Controllers.Api;

/// <param name="Summary">The collar in words, e.g. "10% of the mid, at least $0.10".</param>
public sealed record LimitsResponse(RiskLimits Limits, string Summary);

/// <summary>The prices the fat-finger collar accepts around <see cref="Mid"/>: <see cref="Low"/> to <see cref="High"/>.</summary>
public sealed record CollarRange(decimal Mid, decimal Collar, decimal Low, decimal High);

[ApiController]
[Route("api/limits")]
public class LimitsApiController(RiskLimits limits) : ControllerBase
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

    /// <summary>The limits pre-trade risk checks every order against.</summary>
    [HttpGet]
    public LimitsResponse Get() =>
        new(limits, $"{limits.PriceCollarPercent.ToString("0.##", Us)}% of the mid, at least ${limits.MinCollar.ToString("F2", Us)}");

    /// <summary>
    /// The price range an order at this mid can have without breaking the collar. Same rule as
    /// <see cref="PreTradeRisk.Check"/>: <c>PriceCollarPercent</c> is a percent of the mid, with <c>MinCollar</c> as a floor.
    /// </summary>
    [HttpGet("collar")]
    public ActionResult<CollarRange> Collar(decimal mid)
    {
        if (mid <= 0)
            return Problem("mid must be positive", statusCode: 422);
        var collar = Math.Max(mid * limits.PriceCollarPercent / 100, limits.MinCollar);
        return new CollarRange(mid, collar, Math.Max(mid - collar, 0), mid + collar);
    }
}
