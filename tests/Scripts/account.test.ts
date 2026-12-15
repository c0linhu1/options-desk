import assert from "node:assert/strict";
import { test } from "node:test";
import {
  ACCOUNT_KEY,
  type AccountStore,
  rememberAccount,
  rememberedAccount,
} from "../../src/OptionsDesk.Web/Scripts/account.ts";

function fakeStore(initial: Record<string, string> = {}): AccountStore & { data: Map<string, string> } {
  const data = new Map(Object.entries(initial));
  return {
    data,
    getItem: (key) => data.get(key) ?? null,
    setItem: (key, value) => void data.set(key, value),
  };
}

const blocked: AccountStore = {
  getItem: () => {
    throw new Error("SecurityError");
  },
  setItem: () => {
    throw new Error("QuotaExceededError");
  },
};

test("the last account booked to is prefilled (#48)", () => {
  const store = fakeStore();
  rememberAccount(store, "  HEDGE2 ");
  assert.equal(store.data.get(ACCOUNT_KEY), "HEDGE2");
  assert.equal(rememberedAccount(store, "ACCT1"), "HEDGE2");
});

test("with nothing saved the page's default stays", () => {
  assert.equal(rememberedAccount(fakeStore(), "ACCT1"), "ACCT1");
  assert.equal(rememberedAccount(null, "ACCT1"), "ACCT1");
});

test("a blank or over-long saved account isn't used", () => {
  assert.equal(rememberedAccount(fakeStore({ [ACCOUNT_KEY]: "   " }), "ACCT1"), "ACCT1");
  assert.equal(rememberedAccount(fakeStore({ [ACCOUNT_KEY]: "X".repeat(21) }), "ACCT1"), "ACCT1");
  assert.equal(rememberedAccount(fakeStore({ [ACCOUNT_KEY]: "X".repeat(20) }), "ACCT1"), "X".repeat(20));
});

test("a blank account doesn't overwrite the saved one", () => {
  const store = fakeStore({ [ACCOUNT_KEY]: "HEDGE2" });
  rememberAccount(store, "  ");
  assert.equal(store.data.get(ACCOUNT_KEY), "HEDGE2");
});

test("blocked storage falls back quietly", () => {
  assert.equal(rememberedAccount(blocked, "ACCT1"), "ACCT1");
  assert.doesNotThrow(() => rememberAccount(blocked, "HEDGE2"));
});
