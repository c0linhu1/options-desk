import assert from "node:assert/strict";
import { test } from "node:test";
import { stepStrike } from "../../src/OptionsDesk.Web/Scripts/format.ts";

test("steps an AAPL call up and down one strike, keeping expiry and right", () => {
  assert.equal(stepStrike("AAPL  261120C00230000", 1), "AAPL  261120C00235000");
  assert.equal(stepStrike("AAPL  261120C00230000", -1), "AAPL  261120C00225000");
});

test("keeps the OCC padding for short and compact symbols, and the put side", () => {
  assert.equal(stepStrike("aapl261120p00230000", 1), "AAPL  261120P00235000");
  assert.equal(stepStrike(" NVDA  261218P00140000 ", -1), "NVDA  261218P00135000");
});

test("the result is a symbol the chain renders", () => {
  const next = stepStrike("AAPL  261120C00230000", 1)!;
  assert.equal(next.length, 21);
  assert.match(next, /^[A-Z ]{6}\d{6}[CP]\d{8}$/);
});

test("stock tickers and strikes that would reach zero don't step", () => {
  assert.equal(stepStrike("AAPL", 1), null);
  assert.equal(stepStrike("", -1), null);
  assert.equal(stepStrike("AAPL  261120P00005000", -1), null);
});
