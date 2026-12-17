using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Models;

public sealed record UnderlyingSummary(Underlying Underlying, double AtmVol, DateOnly FrontExpiry);

public sealed record DashboardViewModel(DateOnly AsOf, IReadOnlyList<UnderlyingSummary> Underlyings);

public sealed record ChainViewModel(
    Underlying Underlying,
    IReadOnlyList<Underlying> AllUnderlyings,
    IReadOnlyList<DateOnly> Expiries,
    DateOnly Expiry,
    double TimeToExpiry,
    IReadOnlyList<ChainRow> Rows);

public sealed record PositionsViewModel(IReadOnlyList<PositionRow> Positions)
{
    public decimal TotalMarketValue => Positions.Sum(p => p.MarketValue);
    public decimal TotalRealized => Positions.Sum(p => p.RealizedPnl);
    public decimal TotalUnrealized => Positions.Sum(p => p.UnrealizedPnl);
}

public sealed record TradesViewModel(IReadOnlyList<Trade> Trades, IReadOnlyList<string> Underlyings,
    string? Underlying, string? Trader);

/// <summary>The book's option vega (dollars per vol point) expiring on one date, <see cref="Days"/> calendar days out.</summary>
public sealed record ExpiryVega(DateOnly Expiry, int Days, double Vega);

public sealed record RiskViewModel(
    IReadOnlyList<Exposure> Exposures,
    IReadOnlyDictionary<string, GreekTotals> ByUnderlying,
    GreekTotals Totals,
    RiskLimits Limits,
    ScenarioGrid? Scenarios)
{
    /// <summary>Option vega summed by expiry, nearest first. Stock has no vega and no expiry, so it isn't included.</summary>
    public IReadOnlyList<ExpiryVega> VegaByExpiry
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return Exposures.Where(e => OptionContract.IsOptionSymbol(e.Symbol))
                .GroupBy(e => OptionContract.Parse(e.Symbol).Expiry)
                .OrderBy(g => g.Key)
                .Select(g => new ExpiryVega(g.Key, g.Key.DayNumber - today.DayNumber, g.Sum(e => e.Vega)))
                .ToList();
        }
    }
}

public sealed record PricingRequest(string Symbol, double? Vol = null, decimal? Price = null);

public sealed record PricingResponse(string Symbol, decimal Spot, double TimeToExpiry, double Vol, double Price,
    double Delta, double Gamma, double Vega, double Theta, double Rho);

public record ErrorViewModel(string? RequestId)
{
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
