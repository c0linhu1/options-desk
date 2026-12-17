// The ordering behind click-to-sort tables, kept free of the DOM so it can be tested.

export type SortKey = string | number;

/** A cell's sort key. Numeric columns strip "$", ",", "%" and spaces, so "-$1,200" sorts as -1200; text that
 * isn't a number (e.g. "n/a") sorts below every number. Text columns compare case-insensitively. */
export function sortKey(raw: string, numeric: boolean): SortKey {
  if (!numeric) return raw.toLowerCase();
  const n = Number(raw.replace(/[$,%\s]/g, ""));
  return Number.isNaN(n) ? Number.NEGATIVE_INFINITY : n;
}

export function compareKeys(x: SortKey, y: SortKey, ascending: boolean): number {
  const order = x < y ? -1 : x > y ? 1 : 0;
  return ascending ? order : -order;
}

/** The value for a header's aria-sort attribute. */
export function ariaSort(ascending: boolean): "ascending" | "descending" {
  return ascending ? "ascending" : "descending";
}
