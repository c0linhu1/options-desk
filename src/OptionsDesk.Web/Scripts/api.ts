// Typed calls to the desk's JSON endpoints. Writes carry the antiforgery token rendered into the page.

export type Side = "Buy" | "Sell";

export interface PricingResponse {
  symbol: string;
  spot: number;
  timeToExpiry: number;
  vol: number;
  price: number;
  delta: number;
  gamma: number;
  vega: number;
  theta: number;
  rho: number;
}

export interface TradeTicket {
  symbol: string;
  side: Side;
  quantity: number;
  price: number;
  account: string;
}

export interface BookingResult {
  booked: boolean;
  tradeId: number | null;
  symbol: string;
  settleDate: string | null;
  problems: string[];
}

export interface ChainQuote {
  symbol: string;
  bid: number;
  ask: number;
  vol: number;
  delta: number;
  vega: number;
}

export interface ChainResponse {
  symbol: string;
  spot: number;
  expiry: string;
  rows: { strike: number; call: ChainQuote; put: ChainQuote }[];
}

/** A failed call: the HTTP status (0 when the server couldn't be reached) and the problems to show the trader. */
export class ApiError extends Error {
  readonly status: number;
  readonly problems: string[];

  constructor(status: number, problems: string[]) {
    super(problems.join("; "));
    this.status = status;
    this.problems = problems;
  }
}

/** `fetch`, with a failure to reach the server (offline, VPN down, connection reset) reported as an ApiError with
 * status 0 and a message a trader can act on, instead of the browser's bare "Failed to fetch" TypeError. */
async function send(url: string, init?: RequestInit): Promise<Response> {
  try {
    return await fetch(url, init);
  } catch (e) {
    const reason = e instanceof Error ? e.message : String(e);
    throw new ApiError(0, [`Can't reach the desk server (${reason}). Check the connection and try again.`]);
  }
}

function antiforgeryToken(): string {
  const input = document.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]');
  return input?.value ?? "";
}

async function postJson<T>(url: string, body: unknown, signal?: AbortSignal): Promise<T> {
  const res = await send(url, {
    method: "POST",
    headers: { "Content-Type": "application/json", RequestVerificationToken: antiforgeryToken() },
    body: JSON.stringify(body),
    signal,
  });
  const payload = await res.json().catch(() => null);
  if (!res.ok) {
    const problems: string[] = payload?.problems ?? [payload?.detail ?? payload?.title ?? res.statusText];
    throw new ApiError(res.status, problems);
  }
  return payload as T;
}

export function impliedVol(symbol: string, price: number, signal?: AbortSignal): Promise<PricingResponse> {
  return postJson("/api/pricing", { symbol, price }, signal);
}

export function bookTrade(ticket: TradeTicket): Promise<BookingResult> {
  return postJson("/api/trades", ticket);
}

export async function chain(symbol: string, expiry: string, signal?: AbortSignal): Promise<ChainResponse> {
  const res = await send(`/api/chain/${encodeURIComponent(symbol)}?expiry=${encodeURIComponent(expiry)}`, { signal });
  if (!res.ok) throw new ApiError(res.status, [res.statusText]);
  return (await res.json()) as ChainResponse;
}
