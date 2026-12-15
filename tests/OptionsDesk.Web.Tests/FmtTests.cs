using OptionsDesk.Web.Models;

namespace OptionsDesk.Web.Tests;

public class FmtTests
{
    [Theory]
    [InlineData("-0.4", "$0")]
    [InlineData("-0.49", "$0")]
    [InlineData("0.4", "$0")]
    [InlineData("0", "$0")]
    [InlineData("-0.6", "-$1")]
    [InlineData("-1234.4", "-$1,234")]
    [InlineData("1234.6", "$1,235")]
    [InlineData("-2500000", "-$2,500,000")]
    public void MoneyNeverShowsMinusZero(string amount, string expected)
    {
        Assert.Equal(expected, Fmt.Money(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void MoneyFromDoubleRoundsTheSameWay()
    {
        Assert.Equal("$0", Fmt.Money(-0.3));
        Assert.Equal("-$41", Fmt.Money(-40.7));
    }

    [Fact]
    public void HalfADollarRoundsAwayFromZero()
    {
        Assert.Equal("-$1", Fmt.Money(-0.5m));
        Assert.Equal("$3", Fmt.Money(2.5m));
    }
}
