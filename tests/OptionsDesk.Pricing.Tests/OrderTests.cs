using System.Globalization;
using OptionsDesk.Pricing;

namespace OptionsDesk.Pricing.Tests;

public class OrderTests
{
    private const string Call = "AAPL  261218C00230000";
    private static readonly DateOnly Friday = new(2026, 10, 16);

    private static Order Make(int quantity = 10, decimal price = 5.00m, DateOnly? tradeDate = null, int multiplier = 100) =>
        new(Call, Side.Buy, quantity, price, "trader1", "ACCT1", tradeDate ?? Friday, multiplier);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void RejectsANonPositiveQuantity(int quantity)
    {
        var e = Assert.Throws<ArgumentOutOfRangeException>(() => Make(quantity: quantity));
        Assert.Equal("quantity", e.ParamName);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1.25")]
    public void RejectsANonPositivePrice(string price)
    {
        var e = Assert.Throws<ArgumentOutOfRangeException>(
            () => Make(price: decimal.Parse(price, CultureInfo.InvariantCulture)));
        Assert.Equal("price", e.ParamName);
    }

    [Fact]
    public void NotionalIncludesTheMultiplier()
    {
        Assert.Equal(10 * 5.00m * 100, Make().Notional);
        Assert.Equal(250 * 41.10m, Make(quantity: 250, price: 41.10m, multiplier: 1).Notional);
    }

    [Fact]
    public void AFridayTradeSettlesOnMonday() => Assert.Equal(new DateOnly(2026, 10, 19), Make().SettleDate);

    [Fact]
    public void TheSmallestValidOrderIsAccepted()
    {
        var order = new Order(symbol: "KO", side: Side.Buy, quantity: 1, price: 0.01m, trader: "trader1",
            account: "ACCT1", tradeDate: Friday);
        Assert.Equal(1, order.Quantity);
        Assert.Equal(0.01m, order.Price);
    }

    [Fact]
    public void StockDefaultsToAMultiplierOfOne()
    {
        var order = new Order(symbol: "XOM", side: Side.Buy, quantity: 250, price: 41.10m, trader: "trader1",
            account: "ACCT1", tradeDate: Friday);
        Assert.Equal(1, order.Multiplier);
        Assert.Equal(10_275.00m, order.Notional);
    }

    [Fact]
    public void NotionalIsPositiveForASell()
    {
        var order = new Order(symbol: Call, side: Side.Sell, quantity: 3, price: 2.50m, trader: "trader1",
            account: "ACCT1", tradeDate: Friday, multiplier: 100);
        Assert.Equal(750m, order.Notional);
    }
}
