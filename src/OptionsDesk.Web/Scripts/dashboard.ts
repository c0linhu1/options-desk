// Dashboard refresh: updates each underlying's spot and ATM vol in place every few seconds while the tab is visible.
import { dashboard } from "./api.js";
import { dashboardCells } from "./format.js";

const REFRESH_MS = 15000;

const table = document.querySelector<HTMLTableElement>("table[data-dashboard]");
if (table) start(table);

function start(table: HTMLTableElement): void {
  const cells = new Map<string, HTMLElement>();
  table.querySelectorAll<HTMLElement>("[data-live]").forEach((el) => cells.set(el.dataset.live!, el));

  async function refresh(): Promise<void> {
    if (document.hidden) return;
    try {
      for (const [key, text] of dashboardCells(await dashboard())) {
        const cell = cells.get(key);
        if (cell) cell.textContent = text;
      }
    } catch {
      // Keep the last values on screen; the next refresh tries again.
    }
  }

  function resume(): void {
    void refresh();
    window.setInterval(refresh, REFRESH_MS);
  }

  // Coming back to the tab refreshes straight away rather than waiting out the interval.
  document.addEventListener("visibilitychange", () => {
    if (!document.hidden) resume();
  });
  window.setInterval(refresh, REFRESH_MS);
}
