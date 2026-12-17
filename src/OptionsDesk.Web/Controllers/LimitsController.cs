using Microsoft.AspNetCore.Mvc;
using OptionsDesk.Pricing;

namespace OptionsDesk.Web.Controllers;

/// <summary>The pre-trade risk limits the desk is running with (the <c>RiskLimits</c> configuration section).</summary>
public class LimitsController(RiskLimits limits) : Controller
{
    public IActionResult Index() => View(limits);
}
