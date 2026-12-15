using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Data;

namespace OptionsDesk.Web.Controllers;

/// <summary>Liveness for the container: 200 when the database is reachable, 503 when it isn't.</summary>
[Route("health")]
public class HealthController(DeskDbContext db, ILogger<HealthController> logger) : ControllerBase
{
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public ContentResult Get()
    {
        bool healthy;
        try
        {
            healthy = db.Database.CanConnect();
        }
        catch (Exception e)
        {
            // Logged here only: the response must not carry connection details.
            logger.LogWarning(e, "Health check couldn't reach the database");
            healthy = false;
        }
        return new ContentResult
        {
            StatusCode = healthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable,
            Content = healthy ? "Healthy" : "Unhealthy",
            ContentType = "text/plain",
        };
    }
}
