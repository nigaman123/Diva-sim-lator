import test from "node:test";
import assert from "node:assert/strict";
import worker from "../src/index.js";

const PLAYER_ID = "a64b2f18-9d2c-4f6d-8b3a-125ae7c9d101";
const endpoint = (id = PLAYER_ID) => "https://diva-save.test/save?id=" + id;

function makeEnv(initial = new Map()) {
  const records = initial;
  return {
    records,
    DIVA_SAVE: {
      async get(key) { return records.has(key) ? records.get(key) : null; },
      async put(key, value) { records.set(key, value); }
    }
  };
}

function jsonRequest(method, body, url = endpoint()) {
  return new Request(url, {
    method,
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body)
  });
}

test("GET returns complete empty save schema", async () => {
  const env = makeEnv();
  const response = await worker.fetch(new Request(endpoint()), env);
  assert.equal(response.status, 200);
  const data = await response.json();
  assert.equal(data.found, false);
  assert.equal(data.money, 120);
  assert.equal(data.waterCount, 0);
  assert.equal(data.snackCount, 0);
  assert.equal(data.bagCount, 0);
  assert.equal(data.shopAffinity.length, 10);
  assert.deepEqual(data.shopAffinity, Array(10).fill(0));
  assert.equal(data.debt, 0);
});

test("PUT stores every progress and item-count field, then GET reads them", async () => {
  const env = makeEnv();
  const payload = {
    money: 840, inventory: 7, fame: 96, storyChapter: 4,
    defeatedRivals: 1, waterCount: 2, snackCount: 3, bagCount: 2,
    shopAffinity: [5,10,15,20,25,30,35,40,45,50], debt: 330, revision: 8
  };
  const put = await worker.fetch(jsonRequest("PUT", payload), env);
  assert.equal(put.status, 200);
  const saved = await put.json();
  assert.equal(saved.ok, true);
  assert.equal(saved.waterCount, 2);
  assert.equal(saved.snackCount, 3);
  assert.equal(saved.bagCount, 2);
  assert.deepEqual(saved.shopAffinity, payload.shopAffinity);

  const get = await worker.fetch(new Request(endpoint()), env);
  assert.equal(get.status, 200);
  const loaded = await get.json();
  for (const [key, value] of Object.entries(payload)) {
    if (Array.isArray(value)) assert.deepEqual(loaded[key], value);
    else assert.equal(loaded[key], value);
  }
});

test("rejects malformed UUIDs", async () => {
  const response = await worker.fetch(new Request(endpoint("not-a-uuid")), makeEnv());
  assert.equal(response.status, 400);
});

test("rejects fractional or out-of-range progress values", async () => {
  const response = await worker.fetch(jsonRequest("PUT", {
    money: 12.5, inventory: 0, fame: 0, storyChapter: 0,
    defeatedRivals: 0, waterCount: 0, snackCount: 0, bagCount: 0, revision: 0
  }), makeEnv());
  assert.equal(response.status, 400);
});

test("rejects invalid debt values", async () => {
  const response = await worker.fetch(jsonRequest("PUT", {
    money: 120, inventory: 0, fame: 0, storyChapter: 0, defeatedRivals: 0,
    waterCount: 0, snackCount: 0, bagCount: 0, debt: 1000001, revision: 0
  }), makeEnv());
  assert.equal(response.status, 400);
});

test("rejects invalid shop affinity arrays", async () => {
  const invalidLength = await worker.fetch(jsonRequest("PUT", {
    money: 120, inventory: 0, fame: 0, storyChapter: 0, defeatedRivals: 0,
    waterCount: 0, snackCount: 0, bagCount: 0, shopAffinity: [1, 2], revision: 0
  }), makeEnv());
  assert.equal(invalidLength.status, 400);

  const invalidValue = await worker.fetch(jsonRequest("PUT", {
    money: 120, inventory: 0, fame: 0, storyChapter: 0, defeatedRivals: 0,
    waterCount: 0, snackCount: 0, bagCount: 0, shopAffinity: [101,0,0,0,0,0,0,0,0,0], revision: 0
  }), makeEnv());
  assert.equal(invalidValue.status, 400);
});

test("rejects malformed JSON and oversized bodies", async () => {
  const malformed = await worker.fetch(new Request(endpoint(), {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: "{"
  }), makeEnv());
  assert.equal(malformed.status, 400);

  const oversized = await worker.fetch(new Request(endpoint(), {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ money: 1, padding: "x".repeat(5000) })
  }), makeEnv());
  assert.equal(oversized.status, 413);
});

test("reports a missing KV binding without throwing", async () => {
  const response = await worker.fetch(new Request(endpoint()), {});
  assert.equal(response.status, 503);
  assert.equal((await response.json()).error, "storage_not_configured");
});

test("handles a corrupted stored record safely", async () => {
  const env = makeEnv(new Map([[PLAYER_ID, "{broken-json"]]));
  const response = await worker.fetch(new Request(endpoint()), env);
  assert.equal(response.status, 500);
  assert.equal((await response.json()).error, "corrupt_saved_record");
});

test("supports CORS preflight", async () => {
  const response = await worker.fetch(new Request(endpoint(), { method: "OPTIONS" }), makeEnv());
  assert.equal(response.status, 200);
  assert.match(response.headers.get("Access-Control-Allow-Methods") || "", /PUT/);
});
