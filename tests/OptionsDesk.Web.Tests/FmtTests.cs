using System.Globalization;
using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class FmtTests
{
    [Theory]
    [InlineData("1234567.4", "$1,234,567")]
    [InlineData("-2500", "-$2,500")]
    [InlineData("0", "$0")]
    public void MoneyPutsTheSignBeforeTheDollar(string value, string expected) =>
        Assert.Equal(expected, Fmt.Money(decimal.Parse(value, CultureInfo.InvariantCulture)));

    [Fact]
    public void MoneyFromADoubleMatchesTheDecimal() => Assert.Equal("-$1,500", Fmt.Money(-1500.0));

    [Theory]
    [InlineData("5", "5.00")]
    [InlineData("4.1", "4.10")]
    [InlineData("1234.56", "1234.56")] // no thousands separator
    public void PriceHasTwoDecimals(string value, string expected) =>
        Assert.Equal(expected, Fmt.Price(decimal.Parse(value, CultureInfo.InvariantCulture)));

    [Fact]
    public void PctScalesAFractionToPercent()
    {
        Assert.Equal("23.1%", Fmt.Pct(0.2312));
        Assert.Equal("1.25%", Fmt.Pct(0.0125, 2));
    }

    [Fact]
    public void NumAndGreekRound()
    {
        Assert.Equal("1,235", Fmt.Num(1234.6));
        Assert.Equal("1,234.57", Fmt.Num(1234.5678, 2));
        Assert.Equal("0.513", Fmt.Greek(0.51344));
        Assert.Equal("-0.042", Fmt.Greek(-0.0421));
    }

    [Theory]
    [InlineData("1", "pos")]
    [InlineData("-0.01", "neg")]
    [InlineData("0", "")]
    public void SignNamesThePnlColour(string value, string expected) =>
        Assert.Equal(expected, Fmt.Sign(decimal.Parse(value, CultureInfo.InvariantCulture)));
}
