using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class RiskController(PortfolioService portfolio, RiskLimits limits) : Controller
{
    public IActionResult Index(string? underlying = null)
    {
        var exposures = portfolio.Exposures();
        var byUnderlying = portfolio.ByUnderlying(exposures);
        var selected = string.IsNullOrWhiteSpace(underlying) ? byUnderlying.Keys.FirstOrDefault() : underlying.Trim();

        ScenarioGrid? scenarios;
        try
        {
            scenarios = selected is null ? null : portfolio.Scenarios(selected);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return NotFound(e.Message);
        }
        return View(new RiskViewModel(exposures, byUnderlying, GreekTotals.Sum(exposures), limits, scenarios));
    }
}
