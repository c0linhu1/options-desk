using System.Text.RegularExpressions;

namespace OptionsDesk.Web.Tests;

public class DashboardTableTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task EveryColumnHeaderHasText()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        var headers = Regex.Matches(html, "<th[^>]*>(.*?)</th>", RegexOptions.Singleline);
        Assert.Equal(7, headers.Count);
        Assert.All(headers, h => Assert.False(string.IsNullOrWhiteSpace(Regex.Replace(h.Groups[1].Value, "<[^>]+>", ""))));
        Assert.Contains("<th><span class=\"visually-hidden\">Chain link</span></th>", html);
    }
}
