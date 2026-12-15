import assert from "node:assert/strict";
import { test } from "node:test";
import { matchesQuery } from "../../src/OptionsDesk.Web/Scripts/search.ts";

const aapl = ["AAPL", "Apple Inc."];
const ko = ["KO", "Coca-Cola Co."];

test("matches the symbol or the name, ignoring case (#68)", () => {
  assert.ok(matchesQuery("aapl", aapl));
  assert.ok(matchesQuery("APPLE", aapl));
  assert.ok(matchesQuery("app", aapl));
  assert.ok(!matchesQuery("msft", aapl));
});

test("an empty or blank query matches everything", () => {
  assert.ok(matchesQuery("", aapl));
  assert.ok(matchesQuery("   ", ko));
});

test("every word has to match, in either field", () => {
  assert.ok(matchesQuery("coca cola", ko));
  assert.ok(matchesQuery("  ko   coca ", ko));
  assert.ok(!matchesQuery("coca pepsi", ko));
});
