using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Models;

/// <summary>One underlying's positions on the Positions page, with their subtotals.</summary>
public sealed record PositionGroup(string Underlying, IReadOnlyList<PositionRow> Positions)
{
    public decimal MarketValue => Positions.Sum(p => p.MarketValue);
    public decimal UnrealizedPnl => Positions.Sum(p => p.UnrealizedPnl);
    public decimal RealizedPnl => Positions.Sum(p => p.RealizedPnl);

    /// <summary>Groups in the order the underlyings first appear, positions in their original order.</summary>
    public static IReadOnlyList<PositionGroup> Of(IEnumerable<PositionRow> rows) =>
        rows.GroupBy(r => r.Underlying).Select(g => new PositionGroup(g.Key, g.ToList())).ToList();
}
