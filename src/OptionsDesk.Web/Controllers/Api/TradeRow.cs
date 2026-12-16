using OptionsDesk.Data;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>A booked trade as the blotter API returns it. Quantity is shares, or contracts for options.</summary>
public sealed record TradeRow(int Id, string Symbol, string Underlying, Side Side, int Quantity, decimal Price,
    int Multiplier, string Trader, string Account, DateOnly TradeDate, DateOnly SettleDate, DateTimeOffset BookedAt)
{
    public static TradeRow From(Trade t) => new(t.Id, t.Symbol, t.Underlying, t.Side, t.Quantity, t.Price,
        t.Multiplier, t.Trader, t.Account, t.TradeDate, t.SettleDate, t.BookedAt);
}
