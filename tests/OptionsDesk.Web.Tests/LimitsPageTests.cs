using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Tests;

public class LimitsPageTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static string Row(string html, string label) =>
        WebUtility.HtmlDecode(Regex.Match(html, $"<th>{label}</th>\\s*<td class=\"num\">([^<]*)</td>").Groups[1].Value);

    [Fact]
    public async Task ShowsTheConfiguredLimits()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Limits");
        Assert.Equal("500 contracts", Row(html, "Order size, options"));
        Assert.Equal("50,000 shares", Row(html, "Order size, stock"));
        Assert.Equal("$5,000,000", Row(html, "Order notional"));
        Assert.Equal("100,000 shares", Row(html, "Delta per underlying"));
        Assert.Equal("$50,000 per vol point", Row(html, "Portfolio vega"));
        Assert.EndsWith("of the mid, at least $0.10", Row(html, "Price collar"));
    }

    [Fact]
    public async Task ShowsTheLimitsTheDeskRunsWith()
    {
        using var custom = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<RiskLimits>();
            s.AddSingleton(new RiskLimits { MaxOrderContracts = 250, MaxOrderNotional = 2_500_000 });
        }));
        var html = await custom.CreateClient().GetStringAsync("/Limits");
        Assert.Equal("250 contracts", Row(html, "Order size, options"));
        Assert.Equal("$2,500,000", Row(html, "Order notional"));
    }

    [Fact]
    public async Task IsInTheNavbar()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        Assert.Contains("<a class=\"nav-link\" href=\"/Limits\">Limits</a>", html);
    }
}
