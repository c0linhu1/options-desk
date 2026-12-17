// Timing for the chain page's live refresh.

/** Normal time between refreshes. */
export const REFRESH_MS = 5000;

/** Longest wait between refreshes while the server keeps failing. */
export const MAX_REFRESH_MS = 60_000;

/** Delay before the next refresh after `failures` failed refreshes in a row: 5 s normally, doubling with each
 * failure (10 s, 20 s, 40 s) up to a minute. */
export function refreshDelay(failures: number): number {
  return Math.min(REFRESH_MS * 2 ** Math.max(failures, 0), MAX_REFRESH_MS);
}
