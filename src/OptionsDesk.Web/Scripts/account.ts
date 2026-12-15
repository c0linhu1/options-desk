// The ticket's account, remembered per browser so a trader who books for another account doesn't retype it.

export const ACCOUNT_KEY = "optionsDesk.ticket.account";

/** The database column holds 20 characters; a longer saved value isn't worth prefilling. */
export const MAX_ACCOUNT_LENGTH = 20;

/** The part of Storage this uses, so tests can pass a fake. */
export interface AccountStore {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
}

/** The account to prefill: the last one booked to, or the page's default when nothing usable is saved. */
export function rememberedAccount(store: AccountStore | null, fallback: string): string {
  let saved: string | null = null;
  try {
    saved = store?.getItem(ACCOUNT_KEY) ?? null;
  } catch {
    // Storage can be blocked by the browser; fall back to the default.
  }
  const account = saved?.trim() ?? "";
  return account && account.length <= MAX_ACCOUNT_LENGTH ? account : fallback;
}

export function rememberAccount(store: AccountStore | null, account: string): void {
  const trimmed = account.trim();
  if (!trimmed) return;
  try {
    store?.setItem(ACCOUNT_KEY, trimmed);
  } catch {
    // Full or blocked storage only costs the convenience.
  }
}
