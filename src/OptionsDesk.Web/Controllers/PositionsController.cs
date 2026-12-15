using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class PositionsController(PortfolioService portfolio) : Controller
{
    /// <summary>Open positions, or every position with <paramref name="closed"/>. Totals always cover them all.</summary>
    public IActionResult Index(bool closed = false)
    {
        var all = new PositionsViewModel(portfolio.Positions());
        ViewData["ShowClosed"] = closed;
        ViewData["Rows"] = closed ? all.Positions : PositionFilter.Open(all.Positions);
        return View(all);
    }
}
