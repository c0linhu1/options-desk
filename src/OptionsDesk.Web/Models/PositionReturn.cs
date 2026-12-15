using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Models;

public static class PositionReturn
{
    /// <summary>
    /// Unrealized P&amp;L as a fraction of what the open position cost (|quantity| x average price x multiplier),
    /// or null for a flat position. A short that has fallen in price is a gain, so it's positive.
    /// </summary>
    public static double? UnrealizedOfCost(PositionRow p)
    {
        var cost = Math.Abs(p.Quantity) * p.AveragePrice * p.Multiplier;
        return cost == 0 ? null : (double)(p.UnrealizedPnl / cost);
    }
}
