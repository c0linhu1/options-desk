import assert from "node:assert/strict";
import { test } from "node:test";
import { MAX_REFRESH_MS, REFRESH_MS, refreshDelay } from "../../src/OptionsDesk.Web/Scripts/refresh.ts";

test("refreshes every five seconds while the server answers", () => {
  assert.equal(REFRESH_MS, 5000);
  assert.equal(refreshDelay(0), 5000);
});

test("doubles the wait after each failure in a row", () => {
  assert.deepEqual([1, 2, 3].map(refreshDelay), [10_000, 20_000, 40_000]);
});

test("never waits more than a minute", () => {
  assert.equal(MAX_REFRESH_MS, 60_000);
  assert.deepEqual([4, 5, 30, 1000].map(refreshDelay), [60_000, 60_000, 60_000, 60_000]);
});

test("a negative count is treated as no failures", () => {
  assert.equal(refreshDelay(-1), 5000);
});
