using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OptionsDesk.Data;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class TradersController(DeskDbContext db, MarketDataService market) : Controller
{
    public IActionResult Index()
    {
        var trades = db.Trades.AsNoTracking().ToList();
        return View(new TradersViewModel(TraderSummary.Of(trades, symbol => market.Resolve(symbol).Mid)));
    }
}
