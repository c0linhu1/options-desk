using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OptionsDesk.Web.Controllers.Api;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class BookingLogTests : IDisposable
{
    private readonly DeskFactory _desk = new();
    private readonly CapturingLoggerProvider _logs = new();
    private readonly WebApplicationFactory<Program> _factory;

    public BookingLogTests() =>
        _factory = _desk.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<ILoggerProvider>(_logs)));

    public void Dispose()
    {
        _factory.Dispose();
        _desk.Dispose();
    }

    private async Task<HttpClient> TradingClientAsync()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/Chain/AAPL");
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", token.Groups[1].Value);
        return client;
    }

    private IEnumerable<Entry> Booking => _logs.Entries.Where(e => e.Category == typeof(TradesApiController).FullName);

    private IReadOnlyDictionary<string, object?> Single(int eventId) =>
        Assert.Single(Booking, e => e.EventId == eventId).Properties;

    [Fact]
    public async Task BookingIsLoggedWithTheTradesFields()
    {
        var client = await TradingClientAsync();
        var response = await client.BookAsync("aapl", "Buy", 100, 228.50m);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var tradeId = (await response.Content.ReadFromJsonAsync<BookingResult>())!.TradeId;

        var p = Single(1);
        Assert.Equal(tradeId, p["TradeId"]);
        Assert.Equal("trader1", p["Trader"]);
        Assert.Equal("Buy", p["Side"]!.ToString());
        Assert.Equal(100, p["Quantity"]);
        Assert.Equal("AAPL", p["Symbol"]);
        Assert.Equal(228.50m, p["Price"]);
        Assert.Equal("ACCT1", p["Account"]);
        Assert.DoesNotContain(Booking, e => e.EventId == 2);
    }

    [Fact]
    public async Task RiskRejectionIsLoggedWithItsProblems()
    {
        var client = await TradingClientAsync();
        var response = await client.BookAsync("AAPL", "Sell", 100, 300m); // far outside the collar
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var p = Single(2);
        Assert.Equal("Sell", p["Side"]!.ToString());
        Assert.Equal(300m, p["Price"]);
        Assert.Contains("from the mid", (string)p["Problems"]!);
        Assert.Equal(LogLevel.Warning, Booking.Single(e => e.EventId == 2).Level);
    }

    [Fact]
    public async Task UnknownSymbolIsLoggedAsARejection()
    {
        var client = await TradingClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await client.BookAsync("NOPE", "Buy", 1, 10m)).StatusCode);
        var p = Single(2);
        Assert.Equal("NOPE", p["Symbol"]);
        Assert.Contains("unknown underlying", (string)p["Problems"]!);
    }

    private sealed record Entry(string Category, int EventId, LogLevel Level,
        IReadOnlyDictionary<string, object?> Properties);

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<Entry> _entries = new();

        public IReadOnlyList<Entry> Entries => _entries.ToList();

        public ILogger CreateLogger(string categoryName) => new Logger(categoryName, _entries);

        public void Dispose()
        {
        }

        private sealed class Logger(string category, ConcurrentQueue<Entry> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var properties = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
                entries.Enqueue(new Entry(category, eventId.Id, logLevel,
                    properties.ToDictionary(kv => kv.Key, kv => kv.Value)));
            }
        }
    }
}
