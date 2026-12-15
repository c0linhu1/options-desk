import assert from "node:assert/strict";
import { test } from "node:test";
import { compareKeys, parseNumber, sortKey } from "../../src/OptionsDesk.Web/Scripts/sort.ts";

const sorted = (cells: string[], numeric: boolean, ascending: boolean) =>
  [...cells].sort((a, b) => compareKeys(sortKey(a, numeric), sortKey(b, numeric), ascending));

test("formatted numbers parse to their value", () => {
  assert.equal(parseNumber("-$1,200"), -1200);
  assert.equal(parseNumber("$45"), 45);
  assert.equal(parseNumber("12.5%"), 12.5);
  assert.equal(parseNumber("0"), 0);
  assert.equal(parseNumber("-0.25"), -0.25);
});

test("blanks and dashes hold no number", () => {
  for (const raw of ["", "  ", "—", "-", "n/a"]) assert.equal(parseNumber(raw), null, JSON.stringify(raw));
});

test("cells without a number sort last ascending (#56)", () => {
  assert.deepEqual(sorted(["$300", "—", "-$1,200", "", "$45"], true, true), ["-$1,200", "$45", "$300", "—", ""]);
});

test("and last descending too", () => {
  assert.deepEqual(sorted(["$300", "—", "-$1,200", "", "$45"], true, false), ["$300", "$45", "-$1,200", "—", ""]);
});

test("a blank cell isn't read as zero", () => {
  assert.deepEqual(sorted(["$5", "", "$0", "-$5"], true, true), ["-$5", "$0", "$5", ""]);
});

test("text columns sort ignoring case", () => {
  assert.deepEqual(sorted(["msft", "AAPL", "Ko"], false, true), ["AAPL", "Ko", "msft"]);
  assert.deepEqual(sorted(["msft", "AAPL", "Ko"], false, false), ["msft", "Ko", "AAPL"]);
});
