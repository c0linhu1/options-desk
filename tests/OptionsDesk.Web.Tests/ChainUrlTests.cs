using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OptionsDesk.Web.Tests;

public class ChainUrlTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private HttpClient NoRedirects() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Theory]
    [InlineData("/Chain/aapl", "/Chain/AAPL")]
    [InlineData("/Chain/Msft", "/Chain/MSFT")]
    [InlineData("/Chain/ko?expiry=2026-11-20", "/Chain/KO?expiry=2026-11-20")]
    public async Task OtherSpellingsRedirectToTheCanonicalUrl(string url, string canonical)
    {
        var response = await NoRedirects().GetAsync(url);
        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(canonical, response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("/Chain/AAPL")]
    [InlineData("/Chain")]
    [InlineData("/Chain/KO?expiry=2026-11-20")]
    public async Task CanonicalUrlsRenderDirectly(string url)
    {
        var response = await NoRedirects().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task FollowingTheRedirectShowsTheChain()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Chain/nvda?expiry=2026-12-18");
        Assert.Contains("data-chain=\"NVDA\" data-expiry=\"2026-12-18\"", html);
    }

    [Fact]
    public async Task UnknownAndUnlistedAreStill404And400()
    {
        var client = NoRedirects();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Chain/nope")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/Chain/AAPL?expiry=2026-10-15")).StatusCode);
    }
}
