using System.Globalization;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Models;

/// <summary>Short display names for instruments: "AAPL 20 Nov 26 230 C" for an option, the ticker for stock.</summary>
public static class ContractLabel
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

    public static string For(string symbol)
    {
        if (!OptionContract.IsOptionSymbol(symbol))
            return symbol;
        var c = OptionContract.Parse(symbol);
        var right = c.Right == OptionRight.Call ? "C" : "P";
        return $"{c.Underlying} {c.Expiry.ToString("dd MMM yy", Us)} {c.Strike.ToString("0", Us)} {right}";
    }

    /// <summary>The OCC symbol as a tooltip for an option; null (no attribute) for stock.</summary>
    public static string? Tooltip(string symbol) => OptionContract.IsOptionSymbol(symbol) ? symbol : null;
}
