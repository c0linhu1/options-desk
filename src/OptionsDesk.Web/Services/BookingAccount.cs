namespace OptionsDesk.Web.Services;

/// <summary>The account a ticket books to: required, and no longer than the trades table's column.</summary>
public static class BookingAccount
{
    public const int MaxLength = 20;

    /// <summary>The account with surrounding spaces trimmed, or the reason it can't be booked to.</summary>
    public static (string Account, string? Problem) Check(string? account)
    {
        var trimmed = account?.Trim() ?? "";
        if (trimmed.Length == 0)
            return (trimmed, "account is required");
        if (trimmed.Length > MaxLength)
            return (trimmed, $"account '{trimmed}' is longer than {MaxLength} characters");
        return (trimmed, null);
    }
}
