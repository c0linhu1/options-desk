import assert from "node:assert/strict";
import { test } from "node:test";
import { dashboardCells } from "../../src/OptionsDesk.Web/Scripts/format.ts";

const rows = [
  { symbol: "AAPL", spot: 228.5, atmVol: 0.2412 },
  { symbol: "SPY", spot: 584.6, atmVol: 0.1508 },
];

test("each underlying refreshes its spot and ATM vol cells", () => {
  assert.deepEqual(
    dashboardCells(rows).map(([key]) => key),
    ["AAPL|spot", "AAPL|vol", "SPY|spot", "SPY|vol"],
  );
});

test("cell text matches the dashboard view's formats", () => {
  const text = Object.fromEntries(dashboardCells(rows));
  assert.equal(text["AAPL|spot"], "228.50");
  assert.equal(text["AAPL|vol"], "24.1%");
  assert.equal(text["SPY|spot"], "584.60");
  assert.equal(text["SPY|vol"], "15.1%");
});
