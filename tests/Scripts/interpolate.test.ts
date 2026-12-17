import assert from "node:assert/strict";
import { test } from "node:test";
import { interpolate } from "../../src/OptionsDesk.Web/Scripts/interpolate.ts";

const smile = [
  { x: 220, y: 0.26 },
  { x: 225, y: 0.25 },
  { x: 230, y: 0.24 },
  { x: 235, y: 0.245 },
];

test("between two strikes it is the straight line between them", () => {
  assert.ok(Math.abs(interpolate(smile, 228.5)! - 0.243) < 1e-12); // 30% of the way from 0.25 to 0.24
  assert.ok(Math.abs(interpolate(smile, 232.5)! - 0.2425) < 1e-12);
});

test("on a strike it is that strike's value", () => {
  assert.equal(interpolate(smile, 225), 0.25);
  assert.equal(interpolate(smile, 220), 0.26);
  assert.equal(interpolate(smile, 235), 0.245);
});

test("outside the strikes, or with no points, there is no value", () => {
  assert.equal(interpolate(smile, 219.99), null);
  assert.equal(interpolate(smile, 240), null);
  assert.equal(interpolate([], 230), null);
});

test("a single point gives its value only at its own x", () => {
  assert.equal(interpolate([{ x: 230, y: 0.2 }], 230), 0.2);
  assert.equal(interpolate([{ x: 230, y: 0.2 }], 231), null);
});
