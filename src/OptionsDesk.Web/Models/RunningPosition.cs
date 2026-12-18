using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Models;

/// <summary>The net position in a trade's symbol once that trade is booked, for the blotter.</summary>
public static class RunningPosition
{
    /// <summary>
    /// Walks <paramref name="trades"/> in booking order, keeping a signed net quantity per symbol (shares for stock,
    /// contracts for options), and returns each trade's net position after it, keyed by trade id.
    /// </summary>
    public static IReadOnlyDictionary<int, int> After(IEnumerable<Trade> trades)
    {
        var net = new Dictionary<string, int>();
        var after = new Dictionary<int, int>();
        foreach (var t in trades)
        {
            var position = net.GetValueOrDefault(t.Symbol) + t.Side.Sign() * t.Quantity;
            net[t.Symbol] = position;
            after[t.Id] = position;
        }
        return after;
    }
}
