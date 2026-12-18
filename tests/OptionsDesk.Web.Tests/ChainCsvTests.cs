using System.Globalization;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class ChainCsvTests : IDisposable
{
    private static readonly IReadOnlyList<DateOnly> Expiries = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 2);
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<string[]> LinesAsync(string url)
    {
        var response = await _factory.CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadAsStringAsync()).TrimEnd('\n').Split('\n');
    }

    [Fact]
    public async Task FrontMonthByDefaultWithACallAndAPutPerStrike()
    {
        var lines = await LinesAsync("/Chain/AAPL/csv");
        Assert.Equal("symbol,underlying,expiry,strike,right,bid,ask,mid,iv,delta,gamma,vega_per_vol_pt,theta_per_day", lines[0]);
        Assert.Equal(1 + 2 * 17, lines.Length);
        Assert.All(lines.Skip(1), l => Assert.Equal(13, l.Split(',').Length));
        Assert.All(lines.Skip(1), l => Assert.Equal(Expiries[0].ToString("yyyy-MM-dd"), l.Split(',')[2]));
        Assert.Equal(["C", "P"], lines.Skip(1).Take(2).Select(l => l.Split(',')[4]));
    }

    [Fact]
    public async Task QuotesMatchTheChain()
    {
        var expiry = Expiries[1];
        var lines = await LinesAsync($"/Chain/MSFT/csv?expiry={expiry:yyyy-MM-dd}");
        IReadOnlyList<ChainRow> chain;
        using (var scope = _factory.Services.CreateScope())
        {
            var market = scope.ServiceProvider.GetRequiredService<MarketDataService>();
            chain = market.Chain(market.GetUnderlying("MSFT"), expiry);
        }

        var quotes = chain.SelectMany(r => new[] { r.Call, r.Put }).ToList();
        Assert.Equal(quotes.Count, lines.Length - 1);
        foreach (var (q, line) in quotes.Zip(lines.Skip(1)))
        {
            var f = line.Split(',');
            Assert.Equal(q.Contract.Symbol, f[0]);
            Assert.Equal(q.Contract.Strike, decimal.Parse(f[3], CultureInfo.InvariantCulture));
            Assert.Equal(q.Bid, decimal.Parse(f[5], CultureInfo.InvariantCulture));
            Assert.Equal(q.Ask, decimal.Parse(f[6], CultureInfo.InvariantCulture));
            Assert.Equal(q.Vol, double.Parse(f[8], CultureInfo.InvariantCulture), 6);
            Assert.Equal(q.Delta, double.Parse(f[9], CultureInfo.InvariantCulture), 6);
        }
    }

    [Fact]
    public async Task NamesTheFileAfterTheUnderlyingAndExpiry()
    {
        var response = await _factory.CreateClient().GetAsync("/Chain/ko/csv");
        Assert.Equal($"KO-{Expiries[0]:yyyy-MM-dd}.csv", response.Content.Headers.ContentDisposition?.FileName);
    }

    [Fact]
    public async Task UnknownUnderlyingIs404AndUnlistedExpiryIs400()
    {
        var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Chain/NOPE/csv")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/Chain/AAPL/csv?expiry=2026-10-15")).StatusCode);
    }
}
