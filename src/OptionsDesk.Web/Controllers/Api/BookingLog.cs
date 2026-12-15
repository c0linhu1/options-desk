using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>Structured log lines for the booking API: each ticket field is its own property.</summary>
internal static partial class BookingLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Information,
        Message = "Booked trade {TradeId}: {Trader} {Side} {Quantity} {Symbol} at {Price} for {Account}")]
    public static partial void Booked(this ILogger logger, int? tradeId, string trader, Side side, int quantity,
        string symbol, decimal price, string account);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning,
        Message = "Rejected {Trader} {Side} {Quantity} {Symbol} at {Price} for {Account}: {Problems}")]
    public static partial void Rejected(this ILogger logger, string trader, Side side, int quantity, string symbol,
        decimal price, string account, string problems);
}
