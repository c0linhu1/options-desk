import assert from "node:assert/strict";
import { afterEach, test } from "node:test";
import { ApiError, chain } from "../../src/OptionsDesk.Web/Scripts/api.ts";

const realFetch = globalThis.fetch;
afterEach(() => {
  globalThis.fetch = realFetch;
});

const respond = (status: number, body: unknown) => {
  globalThis.fetch = async () => new Response(JSON.stringify(body), { status, statusText: status === 404 ? "Not Found" : "" });
};

test("a server that can't be reached is an ApiError with status 0 and a readable message", async () => {
  globalThis.fetch = async () => {
    throw new TypeError("Failed to fetch");
  };
  await assert.rejects(chain("AAPL", "2026-10-16"), (e: unknown) => {
    assert.ok(e instanceof ApiError);
    assert.equal(e.status, 0);
    assert.match(e.problems[0], /^Can't reach the desk server \(Failed to fetch\)/);
    return true;
  });
});

test("an HTTP error keeps its status", async () => {
  respond(404, { title: "Not Found" });
  await assert.rejects(chain("NOPE", "2026-10-16"), (e: unknown) => e instanceof ApiError && e.status === 404);
});

test("a successful response is returned as is", async () => {
  const body = { symbol: "AAPL", spot: 228.5, expiry: "2026-10-16", rows: [] };
  respond(200, body);
  assert.deepEqual(await chain("AAPL", "2026-10-16"), body);
});

test("ApiError joins its problems into the message", () => {
  const e = new ApiError(422, ["one", "two"]);
  assert.equal(e.message, "one; two");
  assert.deepEqual([e.status, e.problems], [422, ["one", "two"]]);
});
