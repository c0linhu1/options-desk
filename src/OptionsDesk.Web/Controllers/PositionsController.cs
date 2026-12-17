using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class PositionsController(PortfolioService portfolio, MarketDataService market) : Controller
{
    public IActionResult Index()
    {
        ViewData["ListedExpiries"] = market.ListedExpiries();
        return View(new PositionsViewModel(portfolio.Positions()));
    }
}
