using OptionsDesk.Data;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Models;

/// <summary>One listed expiry on the underlying page.</summary>
/// <param name="ExpectedMove">One standard deviation of the spot move to expiry, in dollars.</param>
public sealed record TermRow(DateOnly Expiry, int Days, double Forward, double AtmVol, double ExpectedMove)
{
    public static TermRow For(Underlying u, DateOnly expiry, MarketDataService market)
    {
        var spot = (double)u.Spot;
        var days = expiry.DayNumber - market.Today.DayNumber;
        var forward = spot * Math.Exp((market.Rate - u.DividendYield) * market.TimeToExpiry(expiry));
        var vol = market.SmileVol(u, u.Spot, expiry);
        return new TermRow(expiry, days, forward, vol, spot * vol * Math.Sqrt(days / 252.0));
    }
}

public sealed record UnderlyingViewModel(Underlying Underlying, DateOnly AsOf, IReadOnlyList<TermRow> Expiries);
