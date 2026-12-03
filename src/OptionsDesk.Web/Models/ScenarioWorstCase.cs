using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Models;

/// <summary>The scenario with the largest loss: its row (vol shock) and column (spot shock) in the grid.</summary>
public sealed record ScenarioWorstCase(int VolIndex, int SpotIndex, double Pnl, double VolShock, double SpotShock)
{
    /// <summary>The cell with the lowest P&amp;L, or null if no scenario loses money. Ties go to the first found.</summary>
    public static ScenarioWorstCase? Of(ScenarioGrid grid)
    {
        ScenarioWorstCase? worst = null;
        for (var i = 0; i < grid.VolShocks.Count; i++)
        {
            for (var j = 0; j < grid.SpotShocks.Count; j++)
            {
                var pnl = grid.Pnl[i][j];
                if (pnl < 0 && (worst is null || pnl < worst.Pnl))
                    worst = new ScenarioWorstCase(i, j, pnl, grid.VolShocks[i], grid.SpotShocks[j]);
            }
        }
        return worst;
    }
}
