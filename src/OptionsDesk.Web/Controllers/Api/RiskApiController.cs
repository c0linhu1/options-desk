using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>
/// Book Greeks for one underlying: delta in shares, gamma in shares per $1, vega in dollars per vol point, theta in
/// dollars per calendar day. <see cref="DeltaLimitUsed"/> is the share (0.25 = 25%) of the per-underlying delta limit.
/// </summary>
public sealed record UnderlyingRisk(string Underlying, double Delta, double Gamma, double Vega, double Theta,
    double DeltaLimitUsed);

/// <summary>The whole book's Greeks, in the same units, and the share of the portfolio vega limit used.</summary>
public sealed record BookRisk(double Delta, double Gamma, double Vega, double Theta, double VegaLimitUsed,
    IReadOnlyList<UnderlyingRisk> Underlyings);

[ApiController]
[Route("api/risk")]
public class RiskApiController(PortfolioService portfolio, RiskLimits limits) : ControllerBase
{
    /// <summary>
    /// The numbers on the Risk page. Pre-trade risk limits the absolute delta and vega, so a short book uses the
    /// limits as much as a long one.
    /// </summary>
    [HttpGet]
    public BookRisk Get()
    {
        var exposures = portfolio.Exposures();
        var totals = GreekTotals.Sum(exposures);
        var underlyings = portfolio.ByUnderlying(exposures)
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new UnderlyingRisk(kv.Key, kv.Value.Delta, kv.Value.Gamma, kv.Value.Vega, kv.Value.Theta,
                Math.Abs(kv.Value.Delta) / limits.MaxUnderlyingDelta))
            .ToList();
        return new BookRisk(totals.Delta, totals.Gamma, totals.Vega, totals.Theta,
            Math.Abs(totals.Vega) / limits.MaxPortfolioVega, underlyings);
    }
}
