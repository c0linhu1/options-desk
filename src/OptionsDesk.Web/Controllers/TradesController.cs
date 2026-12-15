using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OptionsDesk.Data;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Controllers;

public class TradesController(DeskDbContext db) : Controller
{
    public const int PageSize = 50;

    public IActionResult Index(string? underlying = null, string? trader = null, int page = 1)
    {
        var query = db.Trades.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(underlying))
            query = query.Where(t => t.Underlying == underlying.ToUpper());
        if (!string.IsNullOrWhiteSpace(trader))
            query = query.Where(t => t.Trader == trader);

        var pages = Math.Max(query.Count() / PageSize, 1);
        page = Math.Clamp(page, 1, pages);
        var trades = query.OrderByDescending(t => t.Id).Skip((page - 1) * PageSize).Take(PageSize).ToList();
        var underlyings = db.Underlyings.AsNoTracking().OrderBy(u => u.Symbol).Select(u => u.Symbol).ToList();
        ViewData["Page"] = page;
        ViewData["Pages"] = pages;
        return View(new TradesViewModel(trades, underlyings, underlying, trader));
    }
}
