using System.Text.RegularExpressions;

namespace OptionsDesk.Web.Tests;

public class FilterLabelTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    // These controls have no visible <label>, so each needs an aria-label to be named for screen readers.
    [Theory]
    [InlineData("/Trades", "select", "underlying", "Underlying")]
    [InlineData("/Trades", "input", "trader", "Trader")]
    [InlineData("/Chain/AAPL", "select", "symbol", "Underlying")]
    public async Task FilterControlHasAnAccessibleName(string url, string element, string name, string label)
    {
        var html = await _factory.CreateClient().GetStringAsync(url);
        var control = Assert.Single(Regex.Matches(html, $"<{element} [^>]*name=\"{name}\"[^>]*>"));
        Assert.Contains($"aria-label=\"{label}\"", control.Value);
    }
}
