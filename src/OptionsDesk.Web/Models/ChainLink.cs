using System.Globalization;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Models;

/// <summary>Where on the chain page an instrument lives.</summary>
public static class ChainLink
{
    /// <summary>
    /// The chain URL for a stock ticker or OCC option symbol: a stock's chain, or an option's own expiry on its
    /// underlying's chain. Null for an option whose expiry isn't in <paramref name="listedExpiries"/>, since the chain
    /// page rejects an expiry it doesn't list.
    /// </summary>
    public static string? For(string symbol, IReadOnlyCollection<DateOnly> listedExpiries)
    {
        if (!OptionContract.IsOptionSymbol(symbol))
            return $"/Chain/{Uri.EscapeDataString(symbol.Trim().ToUpperInvariant())}";
        var c = OptionContract.Parse(symbol);
        return listedExpiries.Contains(c.Expiry)
            ? $"/Chain/{Uri.EscapeDataString(c.Underlying)}?expiry={c.Expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"
            : null;
    }
}
