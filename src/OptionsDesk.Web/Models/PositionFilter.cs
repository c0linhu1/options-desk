using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Models;

public static class PositionFilter
{
    /// <summary>The positions still held, dropping ones closed out to a quantity of zero.</summary>
    public static IReadOnlyList<PositionRow> Open(IEnumerable<PositionRow> rows) =>
        rows.Where(p => p.Quantity > 0).ToList();
}
