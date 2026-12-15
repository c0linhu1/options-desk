namespace OptionsDesk.Web.Tests;

public class TicketScriptTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    // ticket.js imports it as a module, so the ticket breaks if it isn't served.
    [Fact]
    public async Task AccountModuleIsServed()
    {
        var response = await _factory.CreateClient().GetAsync("/js/account.js");
        response.EnsureSuccessStatusCode();
        Assert.Contains("rememberedAccount", await response.Content.ReadAsStringAsync());
    }
}
