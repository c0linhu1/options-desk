using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OptionsDesk.Data;
using OptionsDesk.Web.Controllers;

namespace OptionsDesk.Web.Tests;

public class HealthTests : IDisposable
{
    private readonly DeskFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task HealthyWhenTheDatabaseIsReachable()
    {
        var response = await _factory.CreateClient().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public void UnhealthyWithoutConnectionDetailsWhenTheDatabaseIsMissing()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "desk.db");
        var options = new DbContextOptionsBuilder<DeskDbContext>().UseSqlite($"Data Source={path}").Options;
        using var db = new DeskDbContext(options);

        var result = new HealthController(db, NullLogger<HealthController>.Instance).Get();

        Assert.Equal(503, result.StatusCode);
        Assert.Equal("Unhealthy", result.Content);
    }
}
