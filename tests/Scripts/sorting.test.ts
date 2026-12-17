import assert from "node:assert/strict";
import { test } from "node:test";
import { ariaSort, compareKeys, sortKey } from "../../src/OptionsDesk.Web/Scripts/sorting.ts";

const sorted = (raws: string[], numeric: boolean, ascending = true) =>
  [...raws].sort((a, b) => compareKeys(sortKey(a, numeric), sortKey(b, numeric), ascending));

test("formatted money and percents sort by their number", () => {
  assert.equal(sortKey("-$1,200", true), -1200);
  assert.equal(sortKey("$22,850", true), 22850);
  assert.equal(sortKey("23.1%", true), 23.1);
  assert.deepEqual(sorted(["$5", "-$1,200", "$22,850", "$0"], true), ["-$1,200", "$0", "$5", "$22,850"]);
});

test("text that isn't a number sorts below every number", () => {
  assert.equal(sortKey("n/a", true), Number.NEGATIVE_INFINITY);
  assert.deepEqual(sorted(["3", "n/a", "-7"], true), ["n/a", "-7", "3"]);
});

test("text sorts case-insensitively", () => {
  assert.deepEqual(sorted(["msft", "AAPL", "Ko"], false), ["AAPL", "Ko", "msft"]);
});

test("descending reverses the order, and ties stay equal", () => {
  assert.deepEqual(sorted(["1", "3", "2"], true, false), ["3", "2", "1"]);
  assert.equal(compareKeys(2, 2, true), 0);
  assert.ok(compareKeys(2, 2, false) === 0);
});

test("aria-sort names the direction", () => {
  assert.deepEqual([ariaSort(true), ariaSort(false)], ["ascending", "descending"]);
});
