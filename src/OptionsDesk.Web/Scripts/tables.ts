// Click-to-sort for any table header marked data-sort="text" or data-sort="num".
// Numeric cells sort by data-value when present, so formatted money like "-$1,200" sorts correctly.

function cellValue(row: HTMLTableRowElement, index: number, numeric: boolean): string | number {
  const cell = row.cells[index];
  const raw = cell?.dataset.value ?? cell?.textContent?.trim() ?? "";
  if (!numeric) return raw.toLowerCase();
  const n = Number(raw.replace(/[$,%\s]/g, ""));
  return Number.isNaN(n) ? Number.NEGATIVE_INFINITY : n;
}

// A table can have several bodies (one per group); each is sorted on its own, keeping its subtotal rows last.
function sortBy(table: HTMLTableElement, header: HTMLTableCellElement): void {
  const index = header.cellIndex;
  const numeric = header.dataset.sort === "num";
  const ascending = !header.classList.contains("sorted-asc");

  table.querySelectorAll("th[data-sort]").forEach((th) => th.classList.remove("sorted-asc", "sorted-desc"));
  header.classList.add(ascending ? "sorted-asc" : "sorted-desc");

  for (const body of Array.from(table.tBodies)) {
    const rows = Array.from(body.rows);
    const subtotals = rows.filter((row) => row.classList.contains("subtotal"));
    const sorted = rows.filter((row) => !row.classList.contains("subtotal"));
    sorted.sort((a, b) => {
      const x = cellValue(a, index, numeric);
      const y = cellValue(b, index, numeric);
      const order = x < y ? -1 : x > y ? 1 : 0;
      return ascending ? order : -order;
    });
    body.append(...sorted, ...subtotals);
  }
}

document.querySelectorAll<HTMLTableCellElement>("table th[data-sort]").forEach((header) => {
  header.addEventListener("click", () => sortBy(header.closest("table")!, header));
});
