// Click-to-sort for any table header marked data-sort="text" or data-sort="num".
// Numeric cells sort by data-value when present, so formatted money like "-$1,200" sorts correctly.
// Headers are focusable and sort with Enter or Space too, and carry aria-sort for screen readers.
import { ariaSort, compareKeys, sortKey } from "./sorting.js";

function cellValue(row: HTMLTableRowElement, index: number, numeric: boolean): string | number {
  const cell = row.cells[index];
  return sortKey(cell?.dataset.value ?? cell?.textContent?.trim() ?? "", numeric);
}

function sortBy(table: HTMLTableElement, header: HTMLTableCellElement): void {
  const body = table.tBodies[0];
  if (!body) return;
  const index = header.cellIndex;
  const numeric = header.dataset.sort === "num";
  const ascending = !header.classList.contains("sorted-asc");

  table.querySelectorAll<HTMLElement>("th[data-sort]").forEach((th) => {
    th.classList.remove("sorted-asc", "sorted-desc");
    th.removeAttribute("aria-sort");
  });
  header.classList.add(ascending ? "sorted-asc" : "sorted-desc");
  header.setAttribute("aria-sort", ariaSort(ascending));

  const rows = Array.from(body.rows);
  rows.sort((a, b) => compareKeys(cellValue(a, index, numeric), cellValue(b, index, numeric), ascending));
  body.append(...rows);
}

document.querySelectorAll<HTMLTableCellElement>("table th[data-sort]").forEach((header) => {
  header.tabIndex = 0;
  header.addEventListener("click", () => sortBy(header.closest("table")!, header));
  header.addEventListener("keydown", (event) => {
    if (event.key !== "Enter" && event.key !== " ") return;
    event.preventDefault(); // Space would otherwise scroll the page
    sortBy(header.closest("table")!, header);
  });
});
