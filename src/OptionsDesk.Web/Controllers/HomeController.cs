using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class HomeController(MarketDataService market) : Controller
{
    public IActionResult Index()
    {
        var front = market.ListedExpiries()[0];
        var rows = market.Underlyings().Select(u => Summary(u, front)).ToList();
        return View(new DashboardViewModel(market.Today, rows));
    }

    private UnderlyingSummary Summary(Underlying u, DateOnly front)
    {
        var skew = market.SmileVol(u, u.Spot * 0.9m, front) - market.SmileVol(u, u.Spot * 1.1m, front);
        var atm = market.Strikes(u.Spot).MinBy(k => Math.Abs(k - u.Spot));
        var call = market.Quote(u, new OptionContract(u.Symbol, front, atm, OptionRight.Call));
        var put = market.Quote(u, new OptionContract(u.Symbol, front, atm, OptionRight.Put));
        return new UnderlyingSummary(u, market.SmileVol(u, u.Spot, front), front, skew, atm,
            (double)((call.Mid + put.Mid) / u.Spot));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel(Activity.Current?.Id ?? HttpContext.TraceIdentifier));
}
