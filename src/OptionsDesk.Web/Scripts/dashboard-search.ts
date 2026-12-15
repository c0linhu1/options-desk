// Quick search on the dashboard: hides underlyings whose symbol and name don't match what's typed.
import { matchesQuery } from "./search.js";

const input = document.querySelector<HTMLInputElement>("#underlying-search");
const table = document.querySelector<HTMLTableElement>("table[data-searchable]");
const empty = document.querySelector<HTMLElement>("#underlying-search-empty");

if (input && table) {
  const apply = () => {
    let shown = 0;
    for (const row of Array.from(table.tBodies[0]?.rows ?? [])) {
      const match = matchesQuery(input.value, [row.dataset.symbol ?? "", row.dataset.name ?? ""]);
      row.hidden = !match;
      if (match) shown++;
    }
    if (empty) empty.hidden = shown > 0;
  };
  input.addEventListener("input", apply);
  apply(); // the browser may restore the box's text on back/forward
}
