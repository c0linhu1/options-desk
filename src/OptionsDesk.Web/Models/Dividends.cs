using OptionsDesk.Data;

namespace OptionsDesk.Web.Models;

public static class Dividends
{
    /// <summary>
    /// The annual dividend per share the underlying's continuous yield implies at today's spot, to the cent. An estimate
    /// for comparing names, not a declared dividend.
    /// </summary>
    public static decimal AnnualPerShare(Underlying u) =>
        Math.Round(u.Spot * (decimal)u.DividendYield / 100, 2, MidpointRounding.AwayFromZero);
}
