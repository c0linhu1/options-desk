// Display formatting that matches the server-side Fmt helpers.
import type { ChainResponse } from "./api.js";

const integer = new Intl.NumberFormat("en-US", { maximumFractionDigits: 0 });

export function money(x: number): string {
  return (x < 0 ? "-$" : "$") + integer.format(Math.abs(x));
}

export function pct(x: number, decimals = 1): string {
  return `${(x * 100).toFixed(decimals)}%`;
}

export function price(x: number): string {
  return x.toFixed(2);
}

export function greek(x: number): string {
  return x.toFixed(3);
}

/** OCC symbols are 21 characters; anything shorter is treated as a stock ticker. */
export function isOptionSymbol(symbol: string): boolean {
  return /^[A-Z0-9.]{1,6}\s*\d{6}[CP]\d{8}$/.test(symbol.trim().toUpperCase());
}

export const OPTION_MULTIPLIER = 100;

/** Dollars between listed strikes on the chain. */
export const STRIKE_STEP = 5;

/** The OCC symbol of the same option (underlying, expiry, right) one listed strike up (+1) or down (-1), or null
 * for a stock ticker or a step that would take the strike to zero. */
export function stepStrike(symbol: string, direction: 1 | -1): string | null {
  const m = /^([A-Z0-9.]{1,6})\s*(\d{6})([CP])(\d{8})$/.exec(symbol.trim().toUpperCase());
  if (!m) return null;
  const strike = Number(m[4]) / 1000 + direction * STRIKE_STEP;
  if (strike <= 0) return null;
  return `${m[1].padEnd(6)}${m[2]}${m[3]}${String(Math.round(strike * 1000)).padStart(8, "0")}`;
}

/** Ticket default size: 10 contracts for options, 100 shares for stock. */
export function defaultQuantity(isOption: boolean): number {
  return isOption ? 10 : 100;
}

export function quantityUnit(isOption: boolean): string {
  return isOption ? "contracts" : "shares";
}

/** The ticket's quantity after its instrument type is set. A change of type resets it to that type's
 * default, since the old number meant something else; the same type keeps what the trader typed. */
export function quantityForKind(current: string, wasOption: boolean, isOption: boolean): string {
  return isOption === wasOption ? current : String(defaultQuantity(isOption));
}

/** A round step (1, 2, 2.5 or 5 times a power of ten) that splits [min, max] into about `target` parts. */
export function niceStep(min: number, max: number, target = 5): number {
  const raw = (max - min) / target;
  const magnitude = 10 ** Math.floor(Math.log10(raw));
  return [1, 2, 2.5, 5, 10].map((m) => m * magnitude).find((s) => s >= raw) ?? raw;
}

/** Round, evenly spaced tick values covering [min, max]. */
export function niceTicks(min: number, max: number, target = 5): number[] {
  const step = niceStep(min, max, target);
  const ticks: number[] = [];
  for (let t = Math.ceil(min / step) * step; t <= max + step * 1e-9; t += step) ticks.push(Number(t.toFixed(10)));
  return ticks;
}

/** Decimals a percent label needs so ticks `step` apart never print as the same text. */
export function tickDecimals(step: number): number {
  const pct = step * 100;
  for (let d = 0; d < 4; d++) if (Math.abs(Math.round(pct * 10 ** d) - pct * 10 ** d) < 1e-6) return d;
  return 3;
}

/** The chain page cells a refresh updates, as [data-live key, text, new data-price for a bid or ask]. The keys
 * and text match what the chain view renders, so a refresh with unchanged prices changes nothing on screen. */
export function liveCells(data: ChainResponse): [string, string, string | undefined][] {
  const cells: [string, string, string | undefined][] = [];
  for (const row of data.rows) {
    for (const q of [row.call, row.put]) {
      cells.push(
        [`${q.symbol}|delta`, greek(q.delta), undefined],
        [`${q.symbol}|vega`, greek(q.vega), undefined],
        [`${q.symbol}|vol`, pct(q.vol), undefined],
        [`${q.symbol}|bid`, price(q.bid), String(q.bid)],
        [`${q.symbol}|ask`, price(q.ask), String(q.ask)],
      );
    }
  }
  return cells;
}
