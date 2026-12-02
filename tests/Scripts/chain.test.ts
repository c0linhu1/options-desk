import assert from "node:assert/strict";
import { test } from "node:test";
import { liveCells } from "../../src/OptionsDesk.Web/Scripts/format.ts";

const quote = (symbol: string, bid: number, ask: number) => ({ symbol, bid, ask, vol: 0.2312, delta: 0.5134, vega: 0.2 });
const data = {
  symbol: "AAPL",
  spot: 228.5,
  expiry: "2026-10-16",
  rows: [{ strike: 230, call: quote("C230", 4.05, 4.2), put: quote("P230", 5.1, 5.25) }],
};

test("every refreshed cell is keyed by contract and field, as the chain view renders it", () => {
  const keys = liveCells(data).map(([key]) => key);
  assert.deepEqual(keys, [
    "C230|delta", "C230|vega", "C230|vol", "C230|bid", "C230|ask",
    "P230|delta", "P230|vega", "P230|vol", "P230|bid", "P230|ask",
  ]);
});

test("cell text matches the server's formats", () => {
  const text = Object.fromEntries(liveCells(data).map(([key, t]) => [key, t]));
  assert.equal(text["C230|delta"], "0.513");
  assert.equal(text["C230|vega"], "0.200");
  assert.equal(text["C230|vol"], "23.1%");
  assert.equal(text["C230|bid"], "4.05");
  assert.equal(text["P230|ask"], "5.25");
});

test("only bid and ask cells get a new price to fill the ticket with", () => {
  const prices = Object.fromEntries(liveCells(data).map(([key, , p]) => [key, p]));
  assert.equal(prices["C230|bid"], "4.05");
  assert.equal(prices["P230|ask"], "5.25");
  assert.equal(prices["C230|delta"], undefined);
  assert.equal(prices["P230|vol"], undefined);
});
