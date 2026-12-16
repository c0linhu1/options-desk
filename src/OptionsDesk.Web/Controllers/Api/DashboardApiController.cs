using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

public sealed record DashboardRow(string Symbol, decimal Spot, double AtmVol);

[ApiController]
[Route("api/dashboard")]
public class DashboardApiController(MarketDataService market) : ControllerBase
{
    /// <summary>Each underlying's spot and front-month ATM vol, as the dashboard shows them.</summary>
    [HttpGet]
    public IReadOnlyList<DashboardRow> Get()
    {
        var front = market.ListedExpiries()[0];
        return market.Underlyings().Select(u => new DashboardRow(u.Symbol, u.Spot, market.SmileVol(u, u.Spot, front)))
            .ToList();
    }
}
