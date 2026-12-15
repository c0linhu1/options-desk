using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class CalendarController(MarketDataService market) : Controller
{
    public IActionResult Index() => View(CalendarViewModel.Build(market.Today, market.ListedExpiries()));
}
