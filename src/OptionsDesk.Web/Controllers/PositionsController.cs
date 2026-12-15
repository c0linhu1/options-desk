using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class PositionsController(PortfolioService portfolio, MarketDataService market) : Controller
{
    public IActionResult Index()
    {
        var positions = portfolio.Positions();
        ViewData["DollarDelta"] = DollarDelta.BySymbol(portfolio.Exposures(), positions,
            underlying => market.GetUnderlying(underlying).Spot);
        return View(new PositionsViewModel(positions));
    }
}
