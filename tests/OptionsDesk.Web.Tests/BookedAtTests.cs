using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class BookedAtTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static string LastCell(string html) =>
        Regex.Match(html, @"<td title=""([^""]*)"" data-value=""([^""]*)"">([^<]*)</td>\s*</tr>").Value;

    [Fact]
    public async Task ShowsTheBookingTimeInUtc()
    {
        // 14:32:05 in New York (UTC-4 in October) is 18:32:05 UTC.
        var booked = new DateTimeOffset(2026, 10, 14, 14, 32, 5, TimeSpan.FromHours(-4));
        using var factory = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(new FixedTime(booked));
        }));
        var client = factory.CreateClient();
        var html = await client.GetStringAsync("/Chain/AAPL");
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        client.DefaultRequestHeaders.Add("RequestVerificationToken", token);
        Assert.Equal(HttpStatusCode.Created, (await client.BookAsync("KO", "Buy", 100, 69.80m)).StatusCode);

        var blotter = await client.GetStringAsync("/Trades");
        Assert.Contains("<th data-sort=\"text\">Booked (UTC)</th>", blotter);
        var cell = LastCell(blotter);
        Assert.Contains(">18:32:05</td>", cell);
        Assert.Contains("title=\"2026-10-14 18:32:05 UTC\"", cell);
    }

    [Fact]
    public async Task SortsByTheFullTimestamp()
    {
        _factory.AddTrades(("AAPL", Side.Buy, 10, 228.50m));
        var html = WebUtility.HtmlDecode(await _factory.CreateClient().GetStringAsync("/Trades"));
        Assert.Contains("data-value=\"2026-10-14T00:00:00.0000000+00:00\">00:00:00</td>", html);
    }
}
