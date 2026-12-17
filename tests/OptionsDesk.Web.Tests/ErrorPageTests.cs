using Microsoft.AspNetCore.Hosting;

namespace OptionsDesk.Web.Tests;

public class ErrorPageTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task OutsideDevelopmentThereIsNoDeveloperAdvice(string environment)
    {
        using var deployed = _factory.WithWebHostBuilder(b => b.UseEnvironment(environment));
        var html = await deployed.CreateClient().GetStringAsync("/Home/Error");
        Assert.Contains("An error occurred while processing your request.", html);
        Assert.Contains("<strong>Request ID:</strong>", html);
        Assert.DoesNotContain("Development Mode", html);
        Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", html);
    }

    [Fact]
    public async Task DevelopmentKeepsTheAdvice()
    {
        var html = await _factory.CreateClient().GetStringAsync("/Home/Error");
        Assert.Contains("<strong>Request ID:</strong>", html);
        Assert.Contains("Development Mode", html);
    }
}
