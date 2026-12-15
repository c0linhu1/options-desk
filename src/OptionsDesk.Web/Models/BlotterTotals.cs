using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Models;

/// <summary>Totals for the trades on the blotter: count, notional per side, and the average trade on each side.</summary>
public sealed record BlotterTotals(int Count, decimal Bought, decimal Sold, decimal AverageBuy, decimal AverageSell)
{
    public static decimal Notional(Trade t) => t.Quantity * t.Price * t.Multiplier;

    /// <summary>Null for an empty blotter.</summary>
    public static BlotterTotals? Of(IReadOnlyList<Trade> trades)
    {
        if (trades.Count == 0)
            return null;
        var buys = trades.Where(t => t.Side == Side.Buy).Select(Notional).ToList();
        var sells = trades.Where(t => t.Side == Side.Sell).Select(Notional).ToList();
        return new BlotterTotals(trades.Count, buys.Sum(), sells.Sum(), buys.Average(), sells.Average());
    }
}
