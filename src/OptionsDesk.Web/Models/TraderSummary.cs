using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Models;

public sealed record TraderRow(string Trader, int Trades, decimal RealizedPnl, decimal UnrealizedPnl);

public sealed record TradersViewModel(IReadOnlyList<TraderRow> Traders)
{
    public decimal TotalRealized => Traders.Sum(t => t.RealizedPnl);
    public decimal TotalUnrealized => Traders.Sum(t => t.UnrealizedPnl);
}

/// <summary>P&amp;L per trader: each trader's trades replayed into their own positions, average cost as on the book.</summary>
public static class TraderSummary
{
    public static IReadOnlyList<TraderRow> Of(IEnumerable<Trade> trades, Func<string, decimal> mark) =>
        trades.GroupBy(t => t.Trader).Select(g =>
        {
            var positions = new Dictionary<string, Position>();
            foreach (var t in g.OrderBy(t => t.Id))
            {
                if (!positions.TryGetValue(t.Symbol, out var p))
                    positions[t.Symbol] = p = new Position(t.Symbol, t.Multiplier);
                p.Apply(t.Side, t.Quantity, t.Price);
            }
            // RealizedPnl is per share; UnrealizedPnl and MarketValue apply the multiplier themselves.
            var realized = positions.Values.Sum(p => p.RealizedPnl * p.Multiplier);
            var unrealized = positions.Values.Where(p => p.Quantity != 0).Sum(p => p.UnrealizedPnl(mark(p.Symbol)));
            return new TraderRow(g.Key, g.Count(), realized, unrealized);
        }).OrderBy(r => r.Trader, StringComparer.Ordinal).ToList();
}
