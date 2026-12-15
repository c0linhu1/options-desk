using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OptionsDesk.Data;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Tests;

public class BookingAccountTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static Task<HttpResponseMessage> Book(HttpClient client, string account) =>
        client.PostAsJsonAsync("/api/trades",
            new { symbol = "AAPL", side = "Buy", quantity = 10, price = 228.50m, account });

    private int TradeCount()
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<DeskDbContext>().Trades.Count();
    }

    [Theory]
    [InlineData("", "account is required")]
    [InlineData("   ", "account is required")]
    [InlineData("ACCOUNT-NAME-LONGER-THAN-20", "longer than 20 characters")]
    public async Task BadAccountsAreRejectedWithoutBooking(string account, string message)
    {
        var client = await _factory.TradingClientAsync();
        var response = await Book(client, account);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("booked").GetBoolean());
        Assert.Contains(message, body.GetProperty("problems")[0].GetString());
        Assert.Equal(0, TradeCount());
    }

    [Fact]
    public async Task AccountIsTrimmedBeforeBooking()
    {
        var client = await _factory.TradingClientAsync();
        Assert.Equal(HttpStatusCode.Created, (await Book(client, "  ACCT2 ")).StatusCode);
        using var scope = _factory.Services.CreateScope();
        Assert.Equal("ACCT2", scope.ServiceProvider.GetRequiredService<DeskDbContext>().Trades.Single().Account);
    }

    [Fact]
    public void TwentyCharactersFitTheColumn()
    {
        var twenty = new string('A', BookingAccount.MaxLength);
        Assert.Equal((twenty, null), BookingAccount.Check($" {twenty} "));
        Assert.NotNull(BookingAccount.Check(twenty + "A").Problem);
    }
}
