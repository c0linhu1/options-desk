using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class UnderlyingsController(MarketDataService market) : Controller
{
    [HttpGet("/Underlyings/{symbol}")]
    public IActionResult Index(string symbol)
    {
        try
        {
            var u = market.GetUnderlying(symbol);
            var rows = market.ListedExpiries().Select(e => TermRow.For(u, e, market)).ToList();
            return View(new UnderlyingViewModel(u, market.Today, rows));
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return NotFound(e.Message);
        }
    }
}
