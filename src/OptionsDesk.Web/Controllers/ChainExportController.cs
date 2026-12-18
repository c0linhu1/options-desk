using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers;

public class ChainExportController(MarketDataService market) : Controller
{
    private const string Header =
        "symbol,underlying,expiry,strike,right,bid,ask,mid,iv,delta,gamma,vega_per_vol_pt,theta_per_day";

    /// <summary>One expiry of the chain (default: the front month) as CSV, calls then puts at each strike.</summary>
    [HttpGet("/Chain/{symbol}/csv")]
    public IActionResult Csv(string symbol, DateOnly? expiry = null)
    {
        try
        {
            var u = market.GetUnderlying(symbol);
            var selected = expiry ?? market.ListedExpiries()[0];
            var csv = new StringBuilder(Header).Append('\n');
            foreach (var row in market.Chain(u, selected))
            {
                foreach (var q in new[] { row.Call, row.Put })
                {
                    var c = q.Contract;
                    csv.AppendJoin(',',
                        c.Symbol,
                        c.Underlying,
                        c.Expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        c.Strike.ToString(CultureInfo.InvariantCulture),
                        c.Right == OptionRight.Call ? "C" : "P",
                        q.Bid.ToString("F2", CultureInfo.InvariantCulture),
                        q.Ask.ToString("F2", CultureInfo.InvariantCulture),
                        q.Mid.ToString("F3", CultureInfo.InvariantCulture),
                        Num(q.Vol),
                        Num(q.Delta),
                        Num(q.Gamma),
                        Num(q.Vega / 100), // per vol point
                        Num(q.Theta / 365)); // per calendar day
                    csv.Append('\n');
                }
            }
            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv",
                $"{u.Symbol}-{selected:yyyy-MM-dd}.csv");
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return NotFound(e.Message);
        }
        catch (DeskException e)
        {
            return BadRequest(e.Message);
        }
    }

    private static string Num(double x) => x.ToString("0.######", CultureInfo.InvariantCulture);
}
