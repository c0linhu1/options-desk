using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Controllers;

namespace OptionsDesk.Web.Tests;

public class BlotterPagingTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private void Seed(int count, string trader = "trader1")
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeskDbContext>();
        db.Database.EnsureCreated();
        db.Trades.AddRange(Enumerable.Range(0, count).Select(_ => new Trade
        {
            Symbol = "AAPL",
            Underlying = "AAPL",
            Side = Side.Buy,
            Quantity = 100,
            Price = 228.50m,
            Multiplier = 1,
            Trader = trader,
            Account = "ACCT1",
            TradeDate = DeskFactory.AsOf,
            SettleDate = MarketCalendar.SettlementDate(DeskFactory.AsOf),
        }));
        db.SaveChanges();
    }

    private static List<int> Ids(string html) =>
        Regex.Matches(html, @"<tr>\s*<td>(\d+)</td>").Select(m => int.Parse(m.Groups[1].Value)).ToList();

    private static List<string> PageLinks(string html) =>
        Regex.Matches(html, "class=\"page-link\" href=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();

    [Fact]
    public async Task ShowsFiftyTradesAPageNewestFirst()
    {
        Seed(100);
        var client = _factory.CreateClient();

        var first = await client.GetStringAsync("/Trades");
        Assert.Equal(Enumerable.Range(51, 50).Reverse(), Ids(first));
        Assert.Equal(["/Trades?page=1", "/Trades?page=2"], PageLinks(first));

        var second = await client.GetStringAsync("/Trades?page=2");
        Assert.Equal(Enumerable.Range(1, 50).Reverse(), Ids(second));
    }

    [Fact]
    public async Task PageOutOfRangeShowsTheNearestPage()
    {
        Seed(100);
        var client = _factory.CreateClient();
        var last = Ids(await client.GetStringAsync("/Trades?page=2"));
        Assert.Equal(last, Ids(await client.GetStringAsync("/Trades?page=9")));
        Assert.Equal(Ids(await client.GetStringAsync("/Trades")), Ids(await client.GetStringAsync("/Trades?page=0")));
    }

    [Fact]
    public async Task PageLinksKeepTheFilters()
    {
        Seed(TradesController.PageSize * 2, "trader2");
        var html = await _factory.CreateClient().GetStringAsync("/Trades?underlying=AAPL&trader=trader2");
        Assert.Equal(TradesController.PageSize, Ids(html).Count);
        const string Link = "/Trades?underlying=AAPL&amp;trader=trader2&amp;page=";
        Assert.Equal([Link + "1", Link + "2"], PageLinks(html));
    }

    [Fact]
    public async Task OnePageNeedsNoLinks()
    {
        Seed(3);
        var html = await _factory.CreateClient().GetStringAsync("/Trades");
        Assert.Equal([3, 2, 1], Ids(html));
        Assert.Empty(PageLinks(html));
    }
}
