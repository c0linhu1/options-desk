using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>A scenario: spot moved by <see cref="SpotShock"/> (a fraction, -0.10 is -10%) and every option's vol by
/// <see cref="VolShockPoints"/> vol points (5 is +5 points, e.g. 20% to 25%).</summary>
public sealed record ScenarioCell(double SpotShock, double VolShockPoints, double Pnl);

/// <param name="Pnl">Dollar P&amp;L of the underlying's positions, one row per vol shock, one column per spot shock.</param>
/// <param name="Worst">The scenario that loses most, or null if none loses money.</param>
public sealed record ScenarioResponse(string Underlying, decimal Spot, IReadOnlyList<double> SpotShocks,
    IReadOnlyList<double> VolShockPoints, double[][] Pnl, ScenarioCell? Worst);

[ApiController]
[Route("api/scenarios")]
public class ScenariosApiController(PortfolioService portfolio) : ControllerBase
{
    /// <summary>The Risk page's scenario grid for one underlying.</summary>
    [HttpGet("{underlying}")]
    public ActionResult<ScenarioResponse> Get(string underlying)
    {
        try
        {
            var grid = portfolio.Scenarios(underlying);
            var worst = ScenarioWorstCase.Of(grid);
            return new ScenarioResponse(grid.Underlying, grid.Spot, grid.SpotShocks,
                grid.VolShocks.Select(Points).ToList(), grid.Pnl,
                worst is null ? null : new ScenarioCell(worst.SpotShock, Points(worst.VolShock), worst.Pnl));
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
    }

    // The grid's vol shocks are added to the vol as fractions: 0.05 is five vol points.
    private static double Points(double volShock) => Math.Round(volShock * 100, 6);
}
