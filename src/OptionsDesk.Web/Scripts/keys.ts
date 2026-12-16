// Keyboard entry for the trade ticket: B / S pick the side, Up / Down step the price by one listed tick.

/** The listed tick at a price: 0.05 at or above $3, 0.01 below, as QuoteBuilder.Tick quotes the chain. */
export function tickAt(price: number): number {
  return price > 3 ? 0.05 : 0.01;
}

/** The price one tick up (1) or down (-1), in whole cents so repeated steps don't drift. Never below $0.01. */
export function stepPrice(price: number, direction: 1 | -1): number {
  const next = Math.round((price + direction * tickAt(price)) * 100) / 100;
  return Math.max(next, 0.01);
}

/** The side a key press picks, or null for any other key. */
export function sideForKey(key: string): "Buy" | "Sell" | null {
  switch (key.toLowerCase()) {
    case "b":
      return "Buy";
    case "s":
      return "Sell";
    default:
      return null;
  }
}
