// Click-to-sort for any table header marked data-sort="text" or data-sort="num".
// Numeric cells sort by data-value when present, so formatted money like "-$1,200" sorts correctly.
import { compareKeys, sortKey } from "./sort.js";

function cellText(row: HTMLTableRowElement, index: number): string {
  const cell = row.cells[index];
  return cell?.dataset.value ?? cell?.textContent?.trim() ?? "";
}

function sortBy(table: HTMLTableElement, header: HTMLTableCellElement): void {
  const body = table.tBodies[0];
  if (!body) return;
  const index = header.cellIndex;
  const numeric = header.dataset.sort === "num";
  const ascending = !header.classList.contains("sorted-asc");

  table.querySelectorAll("th[data-sort]").forEach((th) => th.classList.remove("sorted-asc", "sorted-desc"));
  header.classList.add(ascending ? "sorted-asc" : "sorted-desc");

  const keyed = Array.from(body.rows, (row) => ({ row, key: sortKey(cellText(row, index), numeric) }));
  keyed.sort((a, b) => compareKeys(a.key, b.key, ascending));
  body.append(...keyed.map((k) => k.row));
}

document.querySelectorAll<HTMLTableCellElement>("table th[data-sort]").forEach((header) => {
  header.addEventListener("click", () => sortBy(header.closest("table")!, header));
});
