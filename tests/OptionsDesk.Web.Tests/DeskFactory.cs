using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

/// <summary>The app on a private in-memory database, valued as of a fixed date.</summary>
public sealed partial class DeskFactory : WebApplicationFactory<Program>
{
    public static readonly DateOnly AsOf = new(2026, 10, 14);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public DeskFactory() => _connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<DeskDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DeskDbContext>>();
            services.AddDbContext<DeskDbContext>(o => o.UseSqlite(_connection));
            services.RemoveAll<IValuationClock>();
            services.AddSingleton<IValuationClock>(new FixedClock(AsOf));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }

    /// <summary>A client that has loaded the chain page, so it holds the antiforgery cookie and token.</summary>
    public Task<HttpClient> TradingClientAsync() => TradingClientAsync(this);

    /// <summary>A trading client for <paramref name="factory"/>, e.g. one made by <see cref="WithLimits"/>.</summary>
    public static async Task<HttpClient> TradingClientAsync(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        var html = await client.GetStringAsync("/Chain/AAPL");
        var token = TokenPattern().Match(html).Groups[1].Value;
        client.DefaultRequestHeaders.Add("RequestVerificationToken", token);
        return client;
    }

    /// <summary>
    /// The same app and database with different pre-trade limits. Program.cs binds <c>RiskLimits</c> from configuration
    /// while building the host, so tests replace the registered instance rather than the configuration.
    /// </summary>
    public WebApplicationFactory<Program> WithLimits(RiskLimits limits) =>
        WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.RemoveAll<RiskLimits>();
            services.AddSingleton(limits);
        }));

    /// <summary>
    /// Writes trades straight to the database, dated <see cref="AsOf"/>, without antiforgery or pre-trade risk.
    /// For tests that need a book but aren't testing booking.
    /// </summary>
    public void AddTrades(params (string Symbol, Side Side, int Quantity, decimal Price)[] trades)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        foreach (var (symbol, side, quantity, price) in trades)
        {
            var option = OptionContract.IsOptionSymbol(symbol) ? OptionContract.Parse(symbol) : null;
            db.Trades.Add(new Trade
            {
                Symbol = option?.Symbol ?? symbol.ToUpperInvariant(),
                Underlying = option?.Underlying ?? symbol.ToUpperInvariant(),
                Side = side,
                Quantity = quantity,
                Price = price,
                Multiplier = option?.Multiplier ?? 1,
                Trader = "trader1",
                Account = "ACCT1",
                TradeDate = AsOf,
                SettleDate = MarketCalendar.SettlementDate(AsOf),
                BookedAt = new DateTimeOffset(AsOf.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            });
        }
        db.SaveChanges();
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    private sealed class FixedClock(DateOnly today) : IValuationClock
    {
        public DateOnly Today => today;
    }
}

public static class HttpExtensions
{
    public static Task<HttpResponseMessage> BookAsync(this HttpClient client, string symbol, string side, int quantity,
        decimal price) =>
        client.PostAsJsonAsync("/api/trades", new { symbol, side, quantity, price, account = "ACCT1" });
}
