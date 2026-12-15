using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Data;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>An underlying and its market data. Vol and yield are fractions (0.25 is 25%).</summary>
public sealed record UnderlyingInfo(string Symbol, string Name, string Sector, decimal Spot, double DividendYield,
    double AtmVol, DateOnly FrontExpiry);

[ApiController]
[Route("api/underlyings")]
public class UnderlyingsApiController(MarketDataService market) : ControllerBase
{
    /// <summary>Every underlying, by symbol, with its front-month ATM vol as the dashboard shows it.</summary>
    [HttpGet]
    public IReadOnlyList<UnderlyingInfo> List()
    {
        var front = market.ListedExpiries()[0];
        return market.Underlyings().Select(u => Info(u, front)).ToList();
    }

    [HttpGet("{symbol}")]
    public ActionResult<UnderlyingInfo> Get(string symbol)
    {
        try
        {
            return Info(market.GetUnderlying(symbol), market.ListedExpiries()[0]);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
    }

    private UnderlyingInfo Info(Underlying u, DateOnly front) =>
        new(u.Symbol, u.Name, u.Sector, u.Spot, u.DividendYield, market.SmileVol(u, u.Spot, front), front);
}
