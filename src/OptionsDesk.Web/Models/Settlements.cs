using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Models;

/// <summary>Net cash an account settles on the day: positive is received, negative is paid.</summary>
public sealed record AccountCash(string Account, int Trades, decimal Cash);

public sealed record SettlementsViewModel(DateOnly Date, IReadOnlyList<Trade> Trades, IReadOnlyList<AccountCash> Accounts)
{
    public decimal NetCash => Accounts.Sum(a => a.Cash);

    /// <summary>Cash for one trade: a buy pays its notional, a sell receives it.</summary>
    public static decimal Cash(Trade t) => -t.Side.Sign() * t.Quantity * t.Price * t.Multiplier;

    public static SettlementsViewModel For(DateOnly date, IReadOnlyList<Trade> trades) =>
        new(date, trades, trades.GroupBy(t => t.Account)
            .Select(g => new AccountCash(g.Key, g.Count(), g.Sum(Cash)))
            .OrderBy(a => a.Account, StringComparer.Ordinal)
            .ToList());
}
