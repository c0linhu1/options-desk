// Matching for the dashboard's quick search, without the DOM so the node tests can import it.

/** True when every word of the query appears in one of the fields, ignoring case. An empty query matches. */
export function matchesQuery(query: string, fields: string[]): boolean {
  const words = query.trim().toLowerCase().split(/\s+/).filter((w) => w);
  const haystack = fields.map((f) => f.toLowerCase());
  return words.every((w) => haystack.some((f) => f.includes(w)));
}
