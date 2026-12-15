using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class SettlementsController(DeskDbContext db, IValuationClock clock) : Controller
{
    public IActionResult Index(DateOnly? date = null)
    {
        var day = date ?? MarketCalendar.SettlementDate(clock.Today);
        // Trades are T+1: a day's settlements are the trades booked the day before.
        var tradeDate = day.AddDays(-1);
        var trades = db.Trades.AsNoTracking().Where(t => t.TradeDate == tradeDate).OrderBy(t => t.Id).ToList();
        return View(SettlementsViewModel.For(day, trades));
    }
}
