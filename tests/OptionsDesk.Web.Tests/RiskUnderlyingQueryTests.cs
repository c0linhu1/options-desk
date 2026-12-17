using System.Net;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class RiskUnderlyingQueryTests : IDisposable
{
    private static readonly DateOnly Front = MarketCalendar.NextMonthlyExpiries(DeskFactory.AsOf, 1)[0];
    private static readonly string Call = new OptionContract("AAPL", Front, 230, OptionRight.Call).Symbol;
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("/Risk?underlying=")]
    [InlineData("/Risk?underlying=%20")]
    public async Task EmptyUnderlyingOnAFlatBookShowsTheFlatPage(string url)
    {
        var html = await _factory.CreateClient().GetStringAsync(url);
        Assert.Contains("The book is flat.", html);
    }

    [Fact]
    public async Task UnknownUnderlyingOnAFlatBookIs404()
    {
        var response = await _factory.CreateClient().GetAsync("/Risk?underlying=NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("unknown underlying NOPE", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnknownUnderlyingWithPositionsIs404()
    {
        _factory.AddTrades((Call, Side.Buy, 10, 4.00m));
        var response = await _factory.CreateClient().GetAsync("/Risk?underlying=NOPE");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/Risk?underlying=")]
    [InlineData("/Risk?underlying=aapl")]
    [InlineData("/Risk?underlying=%20AAPL%20")]
    public async Task EmptyOrDifferentlyTypedUnderlyingShowsItsScenarios(string url)
    {
        _factory.AddTrades((Call, Side.Buy, 10, 4.00m));
        var html = await _factory.CreateClient().GetStringAsync(url);
        Assert.Contains("AAPL scenario P&amp;L", html);
    }

    [Fact]
    public async Task UnderlyingWithoutPositionsShowsAFlatGrid()
    {
        _factory.AddTrades((Call, Side.Buy, 10, 4.00m));
        var html = await _factory.CreateClient().GetStringAsync("/Risk?underlying=KO");
        Assert.Contains("KO scenario P&amp;L", html);
        Assert.DoesNotContain("scenario-worst", html);
    }
}
