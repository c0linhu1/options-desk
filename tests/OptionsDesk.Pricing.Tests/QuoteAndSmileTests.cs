using System.Globalization;
using OptionsDesk.Pricing;

namespace OptionsDesk.Pricing.Tests;

public class QuoteBuilderTests
{
    private static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("0.01", "0.01")]
    [InlineData("2.99", "0.01")]
    [InlineData("3", "0.05")]
    [InlineData("3.01", "0.05")]
    [InlineData("250", "0.05")]
    public void TickIsFiveCentsFromThreeDollars(string price, string tick)
    {
        Assert.Equal(D(tick), QuoteBuilder.Tick(D(price)));
    }

    // Half-spread is 2% of the theo with a 2.5 cent floor; bid rounds down and ask up to the theo's tick.
    [Theory]
    [InlineData(5.0, "4.90", "5.10")]
    [InlineData(250.0, "245", "255")]
    [InlineData(12.37, "12.10", "12.65")]
    [InlineData(1.234, "1.20", "1.26")]
    [InlineData(3.02, "2.95", "3.10")]
    [InlineData(2.99, "2.93", "3.05")]
    public void QuotesAroundTheTheo(double theo, string bid, string ask)
    {
        Assert.Equal((D(bid), D(ask)), QuoteBuilder.TwoSided(theo));
    }

    [Theory]
    [InlineData(0.01, "0.04")]
    [InlineData(0.0, "0.03")]
    public void CheapOptionsAreBidAtZero(double theo, string ask)
    {
        Assert.Equal((0m, D(ask)), QuoteBuilder.TwoSided(theo));
    }

    [Fact]
    public void QuotesStraddleTheTheoOnTheTick()
    {
        for (var theo = 0.01; theo < 60; theo = theo * 1.07 + 0.003)
        {
            var (bid, ask) = QuoteBuilder.TwoSided(theo);
            var tick = QuoteBuilder.Tick((decimal)theo);
            Assert.True(bid <= (decimal)theo && (decimal)theo < ask, $"{theo}: {bid} / {ask}");
            Assert.Equal(0m, bid % tick);
            Assert.Equal(0m, ask % tick);
        }
    }
}

public class VolSmileTests
{
    private static readonly VolSmile Smile = new(BaseVol: 0.20, Skew: -0.10, Curvature: 0.05);

    [Fact]
    public void AtTheForwardTheVolIsTheBaseVol()
    {
        double spot = 100, t = 0.5, rate = 0.04, div = 0.01;
        var forward = spot * Math.Exp((rate - div) * t);
        Assert.Equal(0.20, Smile.Vol(spot, forward, t, rate, div), 12);
    }

    // m = ln(K / F) / sqrt(t); with no carry F = spot. K = 110, t = 0.25: m = ln(1.1) / 0.5 = 0.190620.
    [Theory]
    [InlineData(110, 0.182754770114)]
    [InlineData(90, 0.223292270784)]
    public void FollowsTheQuadraticInScaledMoneyness(double strike, double expected)
    {
        Assert.Equal(expected, Smile.Vol(100, strike, 0.25, 0, 0), 12);
    }

    [Fact]
    public void NegativeSkewPutsMoreVolOnLowStrikes()
    {
        Assert.True(Smile.Vol(100, 90, 0.25, 0, 0) > Smile.Vol(100, 110, 0.25, 0, 0));
    }

    [Fact]
    public void FlattensWithTime()
    {
        var near = Smile.Vol(100, 80, 0.1, 0, 0);
        var far = Smile.Vol(100, 80, 2.0, 0, 0);
        Assert.True(Math.Abs(far - 0.20) < Math.Abs(near - 0.20), $"near {near}, far {far}");
    }

    [Fact]
    public void NeverGoesBelowTheFloor()
    {
        var steep = new VolSmile(0.10, -0.50, 0);
        Assert.Equal(VolSmile.MinVol, steep.Vol(100, 200, 0.25, 0, 0));
    }

    [Fact]
    public void TimeUnderADayIsScaledAsOneDay()
    {
        Assert.Equal(Smile.Vol(100, 105, 1 / 365.0, 0, 0), Smile.Vol(100, 105, 0, 0, 0));
        Assert.True(double.IsFinite(Smile.Vol(100, 105, 0, 0, 0)));
    }
}
