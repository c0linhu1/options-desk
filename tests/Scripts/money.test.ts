import assert from "node:assert/strict";
import { test } from "node:test";
import { money } from "../../src/OptionsDesk.Web/Scripts/format.ts";

test("an amount that rounds to zero dollars shows as $0, not -$0 (#47)", () => {
  for (const x of [-0.4, -0.49, 0.4, 0, -0]) assert.equal(money(x), "$0", String(x));
});

test("other amounts keep their sign and thousands separators", () => {
  assert.equal(money(-0.6), "-$1");
  assert.equal(money(-1234.4), "-$1,234");
  assert.equal(money(1234.6), "$1,235");
  assert.equal(money(-2500000), "-$2,500,000");
});
