export default {
  async fetch(request, env) {
    const origin = request.headers.get("Origin") || "*";
    const headers = {
      "Access-Control-Allow-Origin": origin,
      "Access-Control-Allow-Methods": "GET, PUT, OPTIONS",
      "Access-Control-Allow-Headers": "Content-Type",
      "Vary": "Origin",
      "Content-Type": "application/json; charset=utf-8"
    };

    if (request.method === "OPTIONS") return new Response(null, { headers });
    const url = new URL(request.url);
    if (url.pathname !== "/save") return reply({ error: "not_found" }, 404, headers);

    const id = url.searchParams.get("id") || "";
    const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
    if (!uuidPattern.test(id)) return reply({ error: "invalid_id" }, 400, headers);
    if (!env || !env.DIVA_SAVE) return reply({ error: "storage_not_configured" }, 503, headers);

    if (request.method === "GET") {
      const value = await env.DIVA_SAVE.get(id);
      if (!value) return reply(emptySave(), 200, headers);
      try {
        const parsed = JSON.parse(value);
        if (!parsed || typeof parsed !== "object" || Array.isArray(parsed)) return reply({ error: "corrupt_saved_record" }, 500, headers);
        const record = { ...emptySave(), ...parsed, found: true };
        if (!validRecord(record)) return reply({ error: "corrupt_saved_record" }, 500, headers);
        return reply(record, 200, headers);
      } catch {
        return reply({ error: "corrupt_saved_record" }, 500, headers);
      }
    }

    if (request.method === "PUT") {
      const length = Number(request.headers.get("Content-Length") || 0);
      if (length > 4096) return reply({ error: "payload_too_large" }, 413, headers);

      let data;
      try {
        const raw = await request.text();
        if (new TextEncoder().encode(raw).length > 4096) return reply({ error: "payload_too_large" }, 413, headers);
        data = JSON.parse(raw);
      } catch {
        return reply({ error: "invalid_json" }, 400, headers);
      }
      if (!data || typeof data !== "object" || Array.isArray(data)) return reply({ error: "invalid_payload" }, 400, headers);

      const money = integerInRange(data.money, 0, 999999999);
      const inventory = integerInRange(data.inventory, 0, 999999);
      const fame = integerInRange(data.fame ?? 0, 0, 99999999);
      const storyChapter = integerInRange(data.storyChapter ?? 0, 0, 6);
      const defeatedRivals = integerInRange(data.defeatedRivals ?? 0, 0, 3);
      const waterCount = integerInRange(data.waterCount ?? 0, 0, 999999);
      const snackCount = integerInRange(data.snackCount ?? 0, 0, 999999);
      const bagCount = integerInRange(data.bagCount ?? 0, 0, 999999);
      const shopAffinity = normalizeAffinity(data.shopAffinity ?? Array(10).fill(0));
      const debt = integerInRange(data.debt ?? 0, 0, 1000000);
      const revision = integerInRange(data.revision ?? 0, 0, 2147483647);

      const values = [money, inventory, fame, storyChapter, defeatedRivals, waterCount, snackCount, bagCount, debt, revision];
      if (values.some(value => value === null) || shopAffinity === null) return reply({ error: "invalid_values" }, 400, headers);

      const record = {
        found: true, money, inventory, fame, storyChapter, defeatedRivals,
        waterCount, snackCount, bagCount, shopAffinity, debt, revision,
        updatedAt: new Date().toISOString()
      };
      await env.DIVA_SAVE.put(id, JSON.stringify(record));
      return reply({ ok: true, ...record }, 200, headers);
    }

    return reply({ error: "method_not_allowed" }, 405, headers);
  }
};

function integerInRange(value, min, max) {
  const number = Number(value);
  if (!Number.isSafeInteger(number) || number < min || number > max) return null;
  return number;
}

function normalizeAffinity(value) {
  if (!Array.isArray(value) || value.length !== 10) return null;
  if (value.some(item => typeof item !== "number" || !Number.isSafeInteger(item) || item < 0 || item > 100)) return null;
  return value.slice();
}

function validRecord(record) {
  const ranges = [
    ["money", 0, 999999999], ["inventory", 0, 999999],
    ["fame", 0, 99999999], ["storyChapter", 0, 6],
    ["defeatedRivals", 0, 3], ["waterCount", 0, 999999],
    ["snackCount", 0, 999999], ["bagCount", 0, 999999],
    ["debt", 0, 1000000], ["revision", 0, 2147483647]
  ];
  for (const [key, min, max] of ranges) {
    if (!Number.isSafeInteger(record[key]) || record[key] < min || record[key] > max) return false;
  }
  return normalizeAffinity(record.shopAffinity) !== null;
}

function emptySave() {
  return {
    found: false, money: 120, inventory: 0, fame: 0, storyChapter: 0,
    defeatedRivals: 0, waterCount: 0, snackCount: 0, bagCount: 0,
    shopAffinity: Array(10).fill(0), debt: 0, revision: 0
  };
}

function reply(data, status, headers) {
  return new Response(JSON.stringify(data), { status, headers });
}
