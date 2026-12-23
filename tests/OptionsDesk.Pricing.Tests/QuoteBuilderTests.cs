using System.Globalization;
using OptionsDesk.Pricing;

namespace OptionsDesk.Pricing.Tests;

public class QuoteBuilderTests
{
    [Theory]
    [InlineData("3.00", "0.05")]
    [InlineData("12.40", "0.05")]
    [InlineData("2.99", "0.01")]
    [InlineData("0.10", "0.01")]
    public void TickIsAPennyBelowThreeDollars(string price, string tick) =>
        Assert.Equal(decimal.Parse(tick, CultureInfo.InvariantCulture),
            QuoteBuilder.Tick(decimal.Parse(price, CultureInfo.InvariantCulture)));

    [Fact]
    public void AboveThreeDollarsTheSpreadIsTwoPercentEachSideOnNickels()
    {
        var (bid, ask) = QuoteBuilder.TwoSided(5.00);
        Assert.Equal(4.90m, bid);
        Assert.Equal(5.10m, ask);
    }

    [Fact]
    public void ACheapOptionGetsAtLeastTwoAndAHalfCentsEachSide()
    {
        var (bid, ask) = QuoteBuilder.TwoSided(1.00);
        Assert.Equal(0.97m, bid); // 0.975 rounded down to a penny
        Assert.Equal(1.03m, ask); // 1.025 rounded up
    }

    [Fact]
    public void BidNeverGoesNegative()
    {
        var (bid, ask) = QuoteBuilder.TwoSided(0.01);
        Assert.Equal(0m, bid);
        Assert.Equal(0.04m, ask);
    }

    [Fact]
    public void AWorthlessOptionIsStillOfferedAtAPositivePrice()
    {
        var (bid, ask) = QuoteBuilder.TwoSided(0);
        Assert.Equal(0m, bid);
        Assert.True(ask > 0);
    }

    [Fact]
    public void AtThreeDollarsBothSidesAreOnNickels()
    {
        // The tick comes from the theo, so the bid is on a nickel even though it's below $3.
        var (bid, ask) = QuoteBuilder.TwoSided(theo: 3.00);
        Assert.Equal(2.90m, bid);
        Assert.Equal(3.10m, ask);
    }

    [Fact]
    public void JustBelowThreeDollarsBothSidesAreOnPennies()
    {
        // ... and the ask is on a penny even though it's above $3.
        var (bid, ask) = QuoteBuilder.TwoSided(theo: 2.98);
        Assert.Equal(2.92m, bid);
        Assert.Equal(3.04m, ask);
    }

    [Theory]
    [InlineData("2.999", "0.01")]
    [InlineData("3.001", "0.05")]
    public void TickSwitchesExactlyAtThreeDollars(string price, string tick) =>
        Assert.Equal(decimal.Parse(tick, CultureInfo.InvariantCulture),
            QuoteBuilder.Tick(price: decimal.Parse(price, CultureInfo.InvariantCulture)));
}
