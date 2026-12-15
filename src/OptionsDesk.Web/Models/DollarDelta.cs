using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Models;

/// <summary>Delta exposure in dollars: how much stock, in dollars, each position moves like.</summary>
public static class DollarDelta
{
    /// <summary>Delta x multiplier x spot for each open position, keyed by symbol.</summary>
    public static IReadOnlyDictionary<string, double> BySymbol(IEnumerable<Exposure> exposures,
        IEnumerable<PositionRow> positions, Func<string, decimal> spot)
    {
        var multipliers = positions.ToDictionary(p => p.Symbol, p => p.Multiplier);
        return exposures.ToDictionary(e => e.Symbol,
            e => e.Delta * multipliers[e.Symbol] * (double)spot(e.Underlying));
    }
}
