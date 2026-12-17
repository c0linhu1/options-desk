# Conventions

- Greeks are quoted the way the desk reads them: delta in shares, vega per 1 vol point, theta per calendar day, rho per 1% move in rates. Book totals are sums of position Greeks, in the same units.
- Booked prices, positions and P&L are decimal and are rounded only for display. Pricing maths (Black-Scholes, implied vol) runs in double.
- Vol and rates are fractions (0.25 is 25%); time to expiry is in years, ACT/365.
- Dates are exchange dates. Standard monthly options expire on the third Friday, or the business day before when that Friday is an exchange holiday.
- The app pins its default culture to en-US at startup (`Program.cs`), so numbers rendered into views and data attributes use `.` as the decimal separator whatever the server's locale.

## Language and library behaviour

- In a .NET custom numeric format with three sections (positive;negative;zero), a nonzero value that rounds to
  zero under the first or second section's format is formatted with the third section.
- C# `decimal` equality compares values, not scale: `0.010m == 0.01m` is true, `0.010m == 0.0m` is false.
  `decimal.Parse("0.010")` keeps the trailing zero (scale 3).
- `Enumerable.Sum` over an empty sequence of `decimal` returns 0; it doesn't throw (`Average`, `Min` and `Max` do).
- xUnit's `Assert.Equal(expected, actual, precision)` for `double` rounds both values to `precision` decimal
  places before comparing: `Assert.Equal(-30, x, 6)` passes only if `x` is -30 to 6 decimal places. The third
  argument is a number of decimal places, not a tolerance.
- `DateOnly.DayNumber` is the number of days since January 1, 0001, with no break at a year end: Dec 31 2026 is
  739980 and Jan 1 2027 is 739981, so `b.DayNumber - a.DayNumber` is the days between two dates across a year end
  too. `DateOnly` has no `-` operator.
- In C#, for nullable value types (`int?`, `decimal?`, `DateOnly?`, ...), `<`, `>`, `<=`, `>=` return false when
  either side is null, and never throw (lifted comparison). So `from > to` is false if either is null. `==` and
  `!=` differ: `null == null` is true.
