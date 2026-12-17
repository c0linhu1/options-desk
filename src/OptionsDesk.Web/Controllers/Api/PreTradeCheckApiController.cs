using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OptionsDesk.Pricing;
using OptionsDesk.Web.Services;

namespace OptionsDesk.Web.Controllers.Api;

/// <summary>The outcome of a pre-trade check. <see cref="Passes"/> is true when there are no problems.</summary>
public sealed record PreTradeCheckResult(bool Passes, string Symbol, decimal Notional, IReadOnlyList<string> Problems);

[ApiController]
[Route("api/trades/check")]
[AutoValidateAntiforgeryToken]
public class PreTradeCheckApiController(MarketDataService market, PortfolioService portfolio, RiskLimits limits,
    IOptions<DeskOptions> options) : ControllerBase
{
    /// <summary>Runs the pre-trade checks booking would run against the current book, without booking.</summary>
    [HttpPost]
    public ActionResult<PreTradeCheckResult> Check(TradeTicket ticket)
    {
        try
        {
            var instrument = market.Resolve(ticket.Symbol);
            Order order;
            try
            {
                order = new Order(instrument.Symbol, ticket.Side, ticket.Quantity, ticket.Price,
                    options.Value.DefaultTrader, ticket.Account, ticket.TradeDate ?? market.Today);
            }
            catch (ArgumentOutOfRangeException e)
            {
                return new PreTradeCheckResult(false, instrument.Symbol, 0, [e.Message]);
            }

            var exposures = portfolio.Exposures();
            var ctx = new RiskContext(
                instrument.Mid, instrument.Delta, instrument.Vega,
                UnderlyingDelta: exposures.Where(e => e.Underlying == instrument.Underlying.Symbol).Sum(e => e.Delta),
                PortfolioVega: exposures.Sum(e => e.Vega),
                instrument.IsOption);
            var problems = PreTradeRisk.Check(order, ctx, limits);
            return new PreTradeCheckResult(problems.Count == 0, instrument.Symbol, order.Notional, problems);
        }
        catch (DeskException e) when (e.Kind == DeskErrorKind.NotFound)
        {
            return Problem(e.Message, statusCode: 404);
        }
        catch (Exception e) when (e is DeskException or FormatException or ArgumentException)
        {
            return Problem(e.Message, statusCode: 422);
        }
    }
}
