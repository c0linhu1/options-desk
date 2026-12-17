using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>
/// One symbol's trades on the blotter. Quantities are shares for stock and contracts for options; notionals are
/// dollars (quantity x price x multiplier). <see cref="NetQuantity"/> is bought minus sold and
/// <see cref="NetCash"/> is sold notional minus bought notional.
/// </summary>
public sealed record SymbolSummary(string Symbol, string Underlying, int Trades, int Bought, int Sold, int NetQuantity,
    decimal BoughtNotional, decimal SoldNotional, decimal NetCash);

[ApiController]
[Route("api/blotter/summary")]
public class BlotterSummaryApiController(DeskDbContext db) : ControllerBase
{
    /// <summary>Totals per symbol, ordered by underlying then symbol, optionally for one underlying.</summary>
    [HttpGet]
    public IReadOnlyList<SymbolSummary> Get(string? underlying = null)
    {
        var query = db.Trades.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(underlying))
            query = query.Where(t => t.Underlying == underlying.Trim().ToUpper());

        // Trade quantities are always positive; the side says which way the trade went.
        return query.AsEnumerable()
            .GroupBy(t => (t.Symbol, t.Underlying))
            .Select(g =>
            {
                var bought = g.Where(t => t.Side == Side.Buy).ToList();
                var sold = g.Where(t => t.Side == Side.Sell).ToList();
                var boughtNotional = bought.Sum(t => t.Quantity * t.Price * t.Multiplier);
                var soldNotional = sold.Sum(t => t.Quantity * t.Price * t.Multiplier);
                var (boughtQty, soldQty) = (bought.Sum(t => t.Quantity), sold.Sum(t => t.Quantity));
                return new SymbolSummary(g.Key.Symbol, g.Key.Underlying, g.Count(), boughtQty, soldQty,
                    boughtQty - soldQty, boughtNotional, soldNotional, soldNotional - boughtNotional);
            })
            .OrderBy(s => s.Underlying, StringComparer.Ordinal)
            .ThenBy(s => s.Symbol, StringComparer.Ordinal)
            .ToList();
    }
}
