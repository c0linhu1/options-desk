// Live chain: refreshes the chain table's quotes and Greeks in place every few seconds. Quote cells keep
// their data-price current, so clicking one fills the ticket with the price on screen. After failed refreshes
// it waits longer between attempts, and goes back to the normal pace once one succeeds.
import { chain } from "./api.js";
import { liveCells } from "./format.js";
import { refreshDelay } from "./refresh.js";

const table = document.querySelector<HTMLTableElement>("table[data-chain]");
if (table) start(table);

function start(table: HTMLTableElement): void {
  const symbol = table.dataset.chain!;
  const expiry = table.dataset.expiry!;
  const cells = new Map<string, HTMLElement>();
  table.querySelectorAll<HTMLElement>("[data-live]").forEach((el) => cells.set(el.dataset.live!, el));

  let timer: number | undefined;
  let pending: AbortController | null = null;
  let failures = 0;

  function schedule(): void {
    window.clearTimeout(timer);
    if (!document.hidden) timer = window.setTimeout(refresh, refreshDelay(failures));
  }

  // One request at a time: the next is scheduled only once this one has finished.
  async function refresh(): Promise<void> {
    if (pending) return;
    pending = new AbortController();
    try {
      const data = await chain(symbol, expiry, pending.signal);
      for (const [key, text, price] of liveCells(data)) {
        const cell = cells.get(key);
        if (!cell) continue;
        cell.textContent = text;
        if (price !== undefined) cell.dataset.price = price;
      }
      failures = 0;
    } catch (e) {
      if (e instanceof DOMException && e.name === "AbortError") return; // leaving the page
      // Otherwise keep the last prices on screen; the next refresh tries again, a little later each time.
      failures++;
    } finally {
      pending = null;
    }
    schedule();
  }

  document.addEventListener("visibilitychange", () => {
    if (document.hidden) window.clearTimeout(timer);
    else void refresh();
  });
  window.addEventListener("pagehide", () => {
    window.clearTimeout(timer);
    pending?.abort();
  });
  window.addEventListener("pageshow", (e) => {
    if (e.persisted) void refresh(); // restored from the back/forward cache
  });
  schedule();
}
