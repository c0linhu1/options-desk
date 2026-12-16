using Microsoft.AspNetCore.Html;

namespace OptionsDesk.Web.Models;

public static class BlotterFilterText
{
    /// <summary>"No trades for trader <strong>x</strong> in <strong>AAPL</strong>.", naming whichever filters
    /// are set, so an empty blotter says what it was filtered on.</summary>
    public static IHtmlContent NoTrades(string? underlying, string? trader)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(trader))
            parts.Add($"for trader <strong>{trader.Trim()}</strong>");
        if (!string.IsNullOrWhiteSpace(underlying))
            parts.Add($"in <strong>{underlying.Trim().ToUpperInvariant()}</strong>");
        return new HtmlString(parts.Count == 0 ? "No trades." : $"No trades {string.Join(" ", parts)}.");
    }
}
