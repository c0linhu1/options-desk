// Trade ticket on the chain page: clicking a quote fills the ticket, the analytics panel shows
// implied vol and Greeks at the entered price, and submitting books through the API.
import { ApiError, bookTrade, impliedVol, quote, type Side } from "./api.js";
import { greek, isOptionSymbol, money, OPTION_MULTIPLIER, pct, quantityForKind, quantityUnit } from "./format.js";

const form = document.querySelector<HTMLFormElement>("#ticket");
if (form) init(form);

function init(form: HTMLFormElement): void {
  const field = (name: string) => form.elements.namedItem(name) as HTMLInputElement;
  const symbol = field("symbol");
  const quantity = field("quantity");
  const price = field("price");
  const account = field("account");
  const analytics = form.querySelector<HTMLElement>("#ticket-analytics")!;
  const errors = form.querySelector<HTMLElement>("#ticket-errors")!;
  const success = form.querySelector<HTMLElement>("#ticket-success")!;
  const submit = form.querySelector<HTMLButtonElement>("#ticket-submit")!;
  const unitLabel = form.querySelector<HTMLElement>("#ticket-quantity-unit")!;
  const market = form.querySelector<HTMLElement>("#ticket-market")!;
  const bidAsk = form.querySelector<HTMLElement>("#ticket-bid-ask")!;
  const useMid = form.querySelector<HTMLButtonElement>("#ticket-use-mid")!;

  // The quantity's unit depends on the instrument: contracts (x100 shares) for options, shares for stock.
  let ticketIsOption = true;
  function setInstrumentKind(isOption: boolean): void {
    unitLabel.textContent = `(${quantityUnit(isOption)})`;
    quantity.value = quantityForKind(quantity.value, ticketIsOption, isOption);
    ticketIsOption = isOption;
  }

  const side = (): Side => (form.querySelector<HTMLInputElement>('input[name="side"]:checked')?.value as Side) ?? "Buy";
  const setSide = (s: Side) => {
    form.querySelector<HTMLInputElement>(`input[name="side"][value="${s}"]`)!.checked = true;
  };
  const show = (el: HTMLElement, lines: string[] | null) => {
    el.hidden = !lines?.length;
    el.innerHTML = "";
    for (const line of lines ?? []) {
      const div = document.createElement("div");
      div.textContent = line;
      el.append(div);
    }
  };
  const setAnalytic = (name: string, text: string) => {
    analytics.querySelector<HTMLElement>(`[data-field="${name}"]`)!.textContent = text;
  };

  let pending: AbortController | null = null;
  let timer: number | undefined;

  async function refreshAnalytics(): Promise<void> {
    pending?.abort();
    const sym = symbol.value.trim();
    const px = Number(price.value);
    const qty = Number(quantity.value);
    const multiplier = isOptionSymbol(sym) ? OPTION_MULTIPLIER : 1;
    if (!sym || !(px > 0)) {
      analytics.hidden = true;
      return;
    }
    setAnalytic("notional", money(qty * px * multiplier));
    if (!isOptionSymbol(sym)) {
      for (const name of ["vol", "delta", "vega", "theta"]) setAnalytic(name, name === "delta" ? "1.000" : "—");
      analytics.hidden = false;
      return;
    }
    pending = new AbortController();
    try {
      const q = await impliedVol(sym, px, pending.signal);
      setAnalytic("vol", pct(q.vol));
      setAnalytic("delta", greek(q.delta));
      setAnalytic("vega", money(q.vega * qty * multiplier));
      setAnalytic("theta", money(q.theta * qty * multiplier));
      analytics.hidden = false;
    } catch (e) {
      if (e instanceof DOMException && e.name === "AbortError") return;
      for (const name of ["vol", "delta", "vega", "theta"]) setAnalytic(name, "—");
    }
  }

  // The market for the symbol in the ticket, so the trader can see where their price sits.
  let mid: number | null = null;
  let quoteTimer: number | undefined;

  async function refreshMarket(): Promise<void> {
    const sym = symbol.value.trim();
    if (!sym) {
      market.hidden = true;
      return;
    }
    try {
      const q = await quote(sym);
      mid = q.mid;
      bidAsk.textContent = `${q.bid.toFixed(2)} / ${q.ask.toFixed(2)}`;
      useMid.textContent = `Use mid ${q.mid.toFixed(2)}`;
      market.hidden = false;
    } catch {
      mid = null;
      market.hidden = true;
    }
  }

  function scheduleMarket(): void {
    window.clearTimeout(quoteTimer);
    quoteTimer = window.setTimeout(refreshMarket, 250);
  }

  useMid.addEventListener("click", () => {
    if (mid === null) return;
    price.value = mid.toFixed(2);
    void refreshAnalytics();
  });

  function scheduleRefresh(): void {
    window.clearTimeout(timer);
    timer = window.setTimeout(refreshAnalytics, 250);
  }

  function fill(sym: string, s: Side, px: string): void {
    symbol.value = sym;
    setSide(s);
    price.value = px;
    setInstrumentKind(isOptionSymbol(sym));
    show(errors, null);
    show(success, null);
    void refreshAnalytics();
    void refreshMarket();
  }

  document.querySelectorAll<HTMLElement>("[data-quote]").forEach((cell) =>
    cell.addEventListener("click", () => fill(cell.dataset.symbol!, cell.dataset.side as Side, cell.dataset.price!)),
  );
  document.querySelectorAll<HTMLElement>("[data-stock]").forEach((button) =>
    button.addEventListener("click", () => fill(button.dataset.stock!, "Buy", button.dataset.price!)),
  );
  for (const input of [symbol, quantity, price]) input.addEventListener("input", scheduleRefresh);
  symbol.addEventListener("input", scheduleMarket);
  symbol.addEventListener("change", () => setInstrumentKind(isOptionSymbol(symbol.value)));

  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    show(errors, null);
    show(success, null);
    submit.disabled = true;
    try {
      const result = await bookTrade({
        symbol: symbol.value.trim(),
        side: side(),
        quantity: Number(quantity.value),
        price: Number(price.value),
        account: account.value.trim(),
      });
      const unit = quantityUnit(isOptionSymbol(result.symbol));
      show(success, [
        `Booked #${result.tradeId}: ${side()} ${quantity.value} ${unit} ${result.symbol}, settles ${result.settleDate}`,
      ]);
    } catch (e) {
      show(errors, e instanceof ApiError ? e.problems : [String(e)]);
    } finally {
      submit.disabled = false;
    }
  });
}
