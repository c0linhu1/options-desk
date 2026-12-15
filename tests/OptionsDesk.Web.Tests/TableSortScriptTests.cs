namespace OptionsDesk.Web.Tests;

public class TableSortScriptTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    // Every page loads tables.js, which imports sort.js; a missing module would break sorting everywhere.
    [Theory]
    [InlineData("/js/tables.js", "./sort.js")]
    [InlineData("/js/sort.js", "compareKeys")]
    public async Task SortScriptsAreServed(string url, string expected)
    {
        var response = await _factory.CreateClient().GetAsync(url);
        response.EnsureSuccessStatusCode();
        Assert.Contains(expected, await response.Content.ReadAsStringAsync());
    }
}
