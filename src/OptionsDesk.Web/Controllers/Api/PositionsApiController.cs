using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Web.Models;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

public sealed record PositionsResponse(IReadOnlyList<PositionRow> Positions, decimal TotalMarketValue,
    decimal TotalRealized, decimal TotalUnrealized);

[ApiController]
[Route("api/positions")]
public class PositionsApiController(PortfolioService portfolio) : ControllerBase
{
    /// <summary>The positions and totals the Positions page shows.</summary>
    [HttpGet]
    public PositionsResponse Get()
    {
        var page = new PositionsViewModel(portfolio.Positions());
        return new PositionsResponse(page.Positions, page.TotalMarketValue, page.TotalRealized, page.TotalUnrealized);
    }
}
