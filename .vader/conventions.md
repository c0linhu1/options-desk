# Conventions

- Greeks are quoted the way the desk reads them: delta in shares, vega per 1 vol point, theta per calendar day, rho per 1% move in rates. Book totals are sums of position Greeks, in the same units.
- Booked prices, positions and P&L are decimal and are rounded only for display. Pricing maths (Black-Scholes, implied vol) runs in double.
- Vol and rates are fractions (0.25 is 25%); time to expiry is in years, ACT/365.
- Dates are exchange dates. Standard monthly options expire on the third Friday, or the business day before when that Friday is an exchange holiday.
