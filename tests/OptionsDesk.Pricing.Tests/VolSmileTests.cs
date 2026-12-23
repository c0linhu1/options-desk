using OptionsDesk.Pricing;

namespace OptionsDesk.Pricing.Tests;

public class VolSmileTests
{
    [Fact]
    public void AtTheForwardTheVolIsTheBaseVol()
    {
        var smile = new VolSmile(0.25, -0.1, 0.05);
        var forward = 100 * Math.Exp((0.04 - 0.01) * 0.5);
        Assert.Equal(0.25, smile.Vol(100, forward, 0.5, 0.04, 0.01), 12);
    }

    [Fact]
    public void NegativeSkewMakesLowStrikesDearer()
    {
        var smile = new VolSmile(0.25, -0.1, 0);
        Assert.True(smile.Vol(100, 90, 0.5, 0, 0) > smile.Vol(100, 110, 0.5, 0, 0));
    }

    [Fact]
    public void CurvatureLiftsBothWings()
    {
        var smile = new VolSmile(0.25, 0, 0.2);
        Assert.True(smile.Vol(100, 80, 0.5, 0, 0) > 0.25);
        Assert.True(smile.Vol(100, 125, 0.5, 0, 0) > 0.25);
    }

    [Fact]
    public void VolIsFlooredAtTheMinimum()
    {
        var smile = new VolSmile(0.20, 1.0, 0);
        Assert.Equal(VolSmile.MinVol, smile.Vol(100, 50, 0.5, 0, 0));
    }

    [Fact]
    public void AtExpiryTheSmileUsesOneDay()
    {
        var smile = new VolSmile(0.25, -0.1, 0.05);
        Assert.Equal(smile.Vol(100, 110, 1 / 365.0, 0, 0), smile.Vol(100, 110, 0, 0, 0));
    }
}
