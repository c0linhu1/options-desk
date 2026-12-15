// Sort keys and ordering for the click-to-sort tables, kept free of the DOM so the node tests can import them.

/** A cell's sort key: a number (or null when the cell holds none) for numeric columns, lower-case text otherwise. */
export type SortKey = string | number | null;

/** The number in a formatted cell such as "-$1,200" or "12.5%", or null for a blank or a dash. */
export function parseNumber(raw: string): number | null {
  const text = raw.replace(/[$,%\s]/g, "");
  if (text === "") return null;
  const n = Number(text);
  return Number.isFinite(n) ? n : null;
}

export function sortKey(raw: string, numeric: boolean): SortKey {
  return numeric ? parseNumber(raw) : raw.toLowerCase();
}

/** Compares two keys of one column. Cells without a number go last whichever way the column is sorted. */
export function compareKeys(a: SortKey, b: SortKey, ascending: boolean): number {
  if (a === null || b === null) return a === b ? 0 : a === null ? 1 : -1;
  const order = a < b ? -1 : a > b ? 1 : 0;
  return ascending ? order : -order;
}
