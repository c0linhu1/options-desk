import assert from "node:assert/strict";
import { test } from "node:test";
import { sideForKey, stepPrice, tickAt } from "../../src/OptionsDesk.Web/Scripts/keys.ts";

test("the tick is a nickel for prices from $3 up and a penny below", () => {
  assert.equal(tickAt(0.5), 0.01);
  assert.equal(tickAt(2.5), 0.01);
  assert.equal(tickAt(5), 0.05);
  assert.equal(tickAt(12.35), 0.05);
});

test("arrows step the price by one tick", () => {
  assert.equal(stepPrice(2.5, 1), 2.51);
  assert.equal(stepPrice(2.5, -1), 2.49);
  assert.equal(stepPrice(5, 1), 5.05);
  assert.equal(stepPrice(5, -1), 4.95);
});

test("steps land on whole cents", () => {
  assert.equal(stepPrice(1.1, 1), 1.11);
  assert.equal(stepPrice(0.07, 1), 0.08);
  assert.equal(stepPrice(12.35, 1), 12.4);
});

test("the price never steps below a penny", () => {
  assert.equal(stepPrice(0.01, -1), 0.01);
});

test("B and S pick the side, in either case; other keys don't", () => {
  assert.equal(sideForKey("b"), "Buy");
  assert.equal(sideForKey("S"), "Sell");
  assert.equal(sideForKey("x"), null);
  assert.equal(sideForKey("ArrowUp"), null);
});
