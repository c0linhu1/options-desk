import assert from "node:assert/strict";
import { test } from "node:test";
import { niceStep, niceTicks, pct, tickDecimals } from "../../src/OptionsDesk.Web/Scripts/format.ts";

const labels = (min: number, max: number, target: number) =>
  niceTicks(min, max, target).map((v) => pct(v, tickDecimals(niceStep(min, max, target))));

test("a nearly flat smile gets labels that tell its ticks apart", () => {
  assert.equal(niceStep(0.1985, 0.2165, 4), 0.005);
  assert.deepEqual(labels(0.1985, 0.2165, 4), ["20.0%", "20.5%", "21.0%", "21.5%"]);
});

test("a wide range keeps whole-number labels", () => {
  assert.deepEqual(labels(0.168, 0.312, 4), ["20%", "25%", "30%"]);
});

test("a step's decimals are the fewest that show it exactly", () => {
  assert.deepEqual([0.01, 0.005, 0.001, 0.0002, 0.025].map(tickDecimals), [0, 1, 1, 2, 1]);
});

test("ticks lie within the range and are evenly spaced", () => {
  for (const [min, max, target] of [[0.1985, 0.2165, 4], [0.168, 0.312, 4], [187.5, 267.5, 6], [0.05, 2.3, 4]]) {
    const ticks = niceTicks(min, max, target);
    const step = niceStep(min, max, target);
    assert.ok(ticks.length >= 2, `${min}-${max}: ${ticks}`);
    assert.ok(ticks[0] >= min - 1e-9 && ticks.at(-1)! <= max + 1e-9, `${min}-${max}: ${ticks}`);
    ticks.slice(1).forEach((t, i) => assert.ok(Math.abs(t - ticks[i] - step) < 1e-9, `${min}-${max}: ${ticks}`));
  }
});
